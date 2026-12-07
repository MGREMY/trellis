import { addImport, CORE, CORE_GUARDS, isNameTaken, localNameOf, namedImports, removeUnusedImports } from './imports';
import { isStringLiteral, isUndefined, readProperties, unwrap } from './literals';
import { Warnings } from './warnings';

import {
  ArrayLiteralExpression,
  Expression,
  Node,
  ObjectLiteralExpression,
  PropertyAssignment,
  SourceFile,
  SyntaxKind,
} from 'ts-morph';

/** The guards of 0.25 and what replaces them. */
const GUARDS = {
  authGuard: 'authenticatedGuard',
  notAuthGuard: 'anonymousGuard',
  hasRoleGuard: 'authorizedGuard',
} as const;

type OldGuard = keyof typeof GUARDS;

/** A guard of a route that can be rewritten. */
interface Plan {
  element: Expression;
  /** The guard of 0.26 */
  guard: (typeof GUARDS)[OldGuard];
  /** The key of `data` it reads, removed with it */
  dataKey: OldGuard | undefined;
  /** The new guard, given the name it has in the file */
  text: (name: string) => string;
}

/** What a guard of 0.25 reads in the `data` of its route. */
type RouteData =
  | 'opaque'
  | { property: PropertyAssignment; object: ObjectLiteralExpression; entries: Map<string, Expression> }
  | undefined;

class Failure {
  constructor(readonly reason: string) {}
}

/**
 * Rewrites the guards of the routes of a file: `authGuard` becomes `authenticatedGuard`, `notAuthGuard` becomes
 * `anonymousGuard` and `hasRoleGuard` becomes `authorizedGuard`, the options of the two last ones moving from `data`
 * to their arguments. The new guards go to `canMatch`.
 *
 * @param file - The file
 * @param warnings - Receives what could not be rewritten
 */
export function rewriteRouteGuards(file: SourceFile, warnings: Warnings): void {
  const oldGuards = new Map<string, OldGuard>();
  for (const item of namedImports(file, CORE_GUARDS)) {
    if (item.imported in GUARDS) oldGuards.set(item.local, item.imported as OldGuard);
  }
  if (oldGuards.size === 0) return;

  const used = new Set<string>();
  // Decided once: the first rewrite makes the name look taken
  const names = new Map<string, string | undefined>();
  const resolve = (name: string): string | undefined => {
    if (!names.has(name)) {
      names.set(name, localNameOf(file, CORE, name) ?? (isNameTaken(file, name) ? undefined : name));
    }
    return names.get(name);
  };

  for (const route of file.getDescendantsOfKind(SyntaxKind.ObjectLiteralExpression)) {
    // The data of a route it already rewrote is gone
    if (!route.wasForgotten()) rewriteRoute(route, oldGuards, resolve, used, warnings);
  }

  for (const name of used) addImport(file, CORE, name);
  removeUnusedImports(file, CORE_GUARDS, [...Object.keys(GUARDS), 'HasRoleGuardData']);
}

function rewriteRoute(
  route: ObjectLiteralExpression,
  oldGuards: Map<string, OldGuard>,
  resolve: (name: string) => string | undefined,
  used: Set<string>,
  warnings: Warnings
): void {
  const canActivate = route.getProperty('canActivate');
  if (!Node.isPropertyAssignment(canActivate)) return;

  const guards = canActivate.getInitializer();
  if (!Node.isArrayLiteralExpression(guards)) return;

  const elements = guards.getElements().flatMap((element) => {
    const guard = Node.isIdentifier(element) ? oldGuards.get(element.getText()) : undefined;

    return guard === undefined ? [] : [{ element, guard }];
  });
  if (elements.length === 0) return;

  const canMatch = route.getProperty('canMatch');
  const canMatchGuards = canMatch === undefined ? undefined : toArray(canMatch);
  if (canMatch !== undefined && canMatchGuards === undefined) {
    for (const { element, guard } of elements) {
      warnings.addAt(
        element,
        `${element.getText()}: canMatch of the route is not an array literal, move the guard to it by hand (${hint(guard)})`
      );
    }
    return;
  }

  const data = readData(route);
  const plans: Plan[] = [];

  for (const { element, guard } of elements) {
    const plan = planGuard(guard, element, data);
    const name = plan instanceof Failure ? undefined : resolve(plan.guard);

    if (plan instanceof Failure) {
      warnings.addAt(element, `${element.getText()}: ${plan.reason} (${hint(guard)})`);
    } else if (name === undefined) {
      warnings.addAt(
        element,
        `${element.getText()}: the name ${plan.guard} is already used in this file (${hint(guard)})`
      );
    } else {
      plans.push({ ...plan, text: () => plan.text(name) });
    }
  }
  if (plans.length === 0) return;

  const texts = plans.map((plan) => {
    used.add(plan.guard);
    return plan.text('');
  });

  for (const plan of plans) guards.removeElement(plan.element);

  if (canMatchGuards) {
    canMatchGuards.addElements(texts);
  } else {
    route.insertPropertyAssignment(route.getProperties().indexOf(canActivate), {
      name: 'canMatch',
      initializer: `[${texts.join(', ')}]`,
    });
  }
  if (guards.getElements().length === 0) canActivate.remove();

  if (data !== undefined && data !== 'opaque') {
    for (const key of new Set(plans.map((plan) => plan.dataKey))) {
      if (key !== undefined) data.object.getProperty(key)?.remove();
    }
    if (data.object.getProperties().length === 0) data.property.remove();
  }
}

function toArray(property: Node): ArrayLiteralExpression | undefined {
  if (!Node.isPropertyAssignment(property)) return undefined;

  const initializer = property.getInitializer();
  return Node.isArrayLiteralExpression(initializer) ? initializer : undefined;
}

function hint(guard: OldGuard): string {
  switch (guard) {
    case 'authGuard':
      return 'use authenticatedGuard of @mgremy/core in canMatch';
    case 'notAuthGuard':
      return 'use anonymousGuard({ redirectTo }) of @mgremy/core in canMatch, redirectTo being the old returnPath';
    case 'hasRoleGuard':
      return "use authorizedGuard({ roles, mode: 'any' }, { redirectTo: ['/'] }) of @mgremy/core in canMatch, the old defaults being mode 'any' and redirectTo ['/']";
  }
}

function readData(route: ObjectLiteralExpression): RouteData {
  const property = route.getProperty('data');
  const hasSpread = route.getProperties().some((item) => Node.isSpreadAssignment(item));

  if (property === undefined) return hasSpread ? 'opaque' : undefined;
  if (!Node.isPropertyAssignment(property)) return 'opaque';

  const object = unwrap(property.getInitializer());
  const entries = Node.isObjectLiteralExpression(object) ? readProperties(object) : undefined;

  return Node.isObjectLiteralExpression(object) && entries ? { property, object, entries } : 'opaque';
}

function planGuard(guard: OldGuard, element: Expression, data: RouteData): Plan | Failure {
  const target = GUARDS[guard];

  if (guard === 'authGuard') return { element, guard: target, dataKey: undefined, text: (name) => name };

  if (data === 'opaque') return new Failure('the data of the route is not an object literal');

  const entry = data?.entries.get(guard);

  if (guard === 'notAuthGuard') {
    const options = entry === undefined ? undefined : readOptions(entry, ['returnPath']);
    if (options instanceof Failure) return options;

    const returnPath = options?.get('returnPath');
    if (returnPath !== undefined && !isStringLiteral(returnPath) && !Node.isArrayLiteralExpression(returnPath)) {
      return new Failure('data.notAuthGuard.returnPath is not a string or an array literal');
    }

    return {
      element,
      guard: target,
      dataKey: entry === undefined ? undefined : guard,
      text: (name) => `${name}(${returnPath === undefined ? '' : `{ redirectTo: ${returnPath.getText()} }`})`,
    };
  }

  if (entry === undefined) return new Failure('data.hasRoleGuard is missing');

  const options = readOptions(entry, ['roles', 'mode', 'redirectTo']);
  if (options instanceof Failure) return options;

  const roles = options.get('roles');
  const mode = options.get('mode');
  const redirectTo = options.get('redirectTo');

  if (roles === undefined) return new Failure('data.hasRoleGuard.roles is missing');
  if (mode !== undefined && !(isStringLiteral(mode) && ['any', 'all'].includes(mode.getLiteralValue()))) {
    return new Failure("data.hasRoleGuard.mode is not 'any' or 'all'");
  }
  if (redirectTo !== undefined && !isStringLiteral(redirectTo) && !Node.isArrayLiteralExpression(redirectTo)) {
    return new Failure('data.hasRoleGuard.redirectTo is not a string or an array literal');
  }

  // Written out, since 0.26 has other defaults: all the roles instead of any, the forbidden page instead of the home one
  return {
    element,
    guard: target,
    dataKey: guard,
    text: (name) =>
      `${name}({ roles: ${roles.getText()}, mode: ${mode?.getText() ?? "'any'"} }, { redirectTo: ${redirectTo?.getText() ?? "['/']"} })`,
  };
}

/** Reads the options of a guard from its entry of `data`, without the ones set to `undefined`. */
function readOptions(entry: Expression, allowed: string[]): Map<string, Expression> | Failure {
  const object = unwrap(entry);
  const properties = Node.isObjectLiteralExpression(object) ? readProperties(object) : undefined;

  if (properties === undefined) return new Failure('its data is not an object literal');

  const unknown = [...properties.keys()].find((key) => !allowed.includes(key));
  if (unknown !== undefined) return new Failure(`its data has the unexpected key ${unknown}`);

  return new Map([...properties].filter(([, value]) => !isUndefined(value)));
}
