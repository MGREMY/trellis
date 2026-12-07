import { addImport, CORE, isNameTaken, isReference, localNameOf, removeUnusedImports } from './imports';
import { isStringLiteral } from './literals';
import { requirementOf } from './requirement';
import { rewriteTemplateCalls, usesMember } from './template-calls';
import { Warnings } from './warnings';

import { type Tree } from '@nx/devkit';
import {
  CallExpression,
  ClassDeclaration,
  Identifier,
  Node,
  NoSubstitutionTemplateLiteral,
  PropertyDeclaration,
  SourceFile,
  StringLiteral,
  SyntaxKind,
  VariableDeclaration,
} from 'ts-morph';

import { dirname, join, normalize } from 'node:path/posix';

/** A template of a component: its inline text, or a file of the workspace. */
type Template =
  | { kind: 'inline'; literal: StringLiteral | NoSubstitutionTemplateLiteral; text: string }
  | { kind: 'file'; path: string; text: string };

/**
 * Rewrites the calls of `hasRoles` on the authentication service into calls of `isAuthorized` on the authorization
 * service, injected next to it: in the class, its template, and for a variable or an inline `inject()`. A call whose
 * receiver cannot be followed is left, with a warning.
 *
 * @param file - The file
 * @param warnings - Receives what could not be rewritten
 * @param tree - The workspace, for the templates in their own file
 */
export function rewriteHasRoles(file: SourceFile, warnings: Warnings, tree: Tree): void {
  const calls = file.getDescendantsOfKind(SyntaxKind.CallExpression).filter(isHasRolesCall);
  const token = localNameOf(file, CORE, 'AUTH_SERVICE');
  const inject = localNameOf(file, '@angular/core', 'inject') ?? 'inject';
  const claimed = new Set<CallExpression>();
  let changed = false;

  const run = new Run(file, warnings, tree, inject);

  if (token !== undefined) {
    for (const cls of file.getClasses()) {
      for (const property of cls.getProperties()) {
        if (!property.isStatic() && isInjectOf(property.getInitializer(), inject, token)) {
          changed = run.rewriteField(cls, property, calls, claimed) || changed;
        }
      }
    }

    changed = run.rewriteVariablesAndInline(calls, claimed, token) || changed;
  }

  for (const call of calls) {
    if (!claimed.has(call) && !call.wasForgotten()) {
      warnings.addAt(
        call,
        "hasRoles: cannot tell which service it is called on, use isAuthorized({ roles, mode }) of an injected AUTHORIZATION_SERVICE (mode is 'any' when omitted)"
      );
    }
  }

  if (changed) removeUnusedImports(file, CORE, ['AUTH_SERVICE', 'IAuthService']);
}

class Run {
  constructor(
    private readonly _file: SourceFile,
    private readonly _warnings: Warnings,
    private readonly _tree: Tree,
    private readonly _inject: string
  ) {}

  /** Rewrites what uses a field holding the authentication service, drops the field when nothing else does. */
  rewriteField(
    cls: ClassDeclaration,
    field: PropertyDeclaration,
    calls: CallExpression[],
    claimed: Set<CallExpression>
  ): boolean {
    const name = field.getName();
    const own = calls.filter(
      (call) =>
        receiverOf(call)?.getText().replace(/\s/g, '') === `this.${name}` &&
        call.getFirstAncestorByKind(SyntaxKind.ClassDeclaration) === cls
    );
    const templates = this._templatesOf(cls);
    const inTemplates = templates.some((template) => template.text.includes('hasRoles'));
    if (own.length === 0 && !inTemplates) return false;

    let authorization: string | undefined;
    const member = () => (authorization ??= this._authorizationMember(cls, field));
    let changed = false;

    for (const call of [...own].reverse()) {
      if (call.wasForgotten()) continue;
      claimed.add(call);
      const requirement = requirementOf(call.getArguments().map((arg) => arg.getText()));

      if (requirement === undefined) {
        this._warnings.addAt(
          call,
          "hasRoles: unexpected arguments, use isAuthorized({ roles, mode }) of an injected AUTHORIZATION_SERVICE (mode is 'any' when omitted)"
        );
        continue;
      }

      call.replaceWithText(`this.${member()}.isAuthorized(${requirement})`);
      changed = true;
    }

    for (const template of templates) {
      const result = rewriteTemplateCalls(template.text, name, member);

      if (result.rewritten > 0) {
        template.text = result.text;
        this._writeTemplate(template);
        changed = true;
      }
      for (const position of result.failed) this._warnTemplate(template, position);
    }

    if (changed && this._isUnused(cls, field, templates)) field.remove();

    return changed;
  }

  /** Rewrites the calls on a variable holding the service, and on an inline `inject(AUTH_SERVICE)`. */
  rewriteVariablesAndInline(calls: CallExpression[], claimed: Set<CallExpression>, token: string): boolean {
    const groups = new Map<VariableDeclaration, CallExpression[]>();
    const inline: CallExpression[] = [];

    for (const call of calls) {
      // Inside the arguments of a call that was rewritten
      if (claimed.has(call) || call.wasForgotten()) continue;

      const receiver = unwrapReceiver(receiverOf(call));
      if (Node.isIdentifier(receiver)) {
        const declaration = findVariable(receiver);

        if (declaration && isInjectOf(declaration.getInitializer(), this._inject, token)) {
          groups.set(declaration, [...(groups.get(declaration) ?? []), call]);
        }
      } else if (isInjectOf(receiver, this._inject, token)) {
        inline.push(call);
      }
    }

    let changed = false;

    for (const [declaration, group] of groups) {
      changed = this._rewriteVariable(declaration, group, claimed) || changed;
    }

    for (const call of inline.reverse()) {
      claimed.add(call);
      const requirement = requirementOf(call.getArguments().map((arg) => arg.getText()));

      if (requirement === undefined) {
        this._warnings.addAt(
          call,
          "hasRoles: unexpected arguments, use isAuthorized({ roles, mode }) of an injected AUTHORIZATION_SERVICE (mode is 'any' when omitted)"
        );
        continue;
      }

      const authorization = addImport(this._file, CORE, 'AUTHORIZATION_SERVICE');
      call.replaceWithText(`${this._inject}(${authorization}).isAuthorized(${requirement})`);
      changed = true;
    }

    return changed;
  }

  private _rewriteVariable(
    declaration: VariableDeclaration,
    group: CallExpression[],
    claimed: Set<CallExpression>
  ): boolean {
    const statement = declaration.getVariableStatement();
    const scope = statement?.getParent();
    if (!statement || !Node.isStatemented(scope)) return false;

    const requirements = group.map((call) => requirementOf(call.getArguments().map((arg) => arg.getText())));
    group.forEach((call, index) => {
      claimed.add(call);
      if (requirements[index] === undefined) {
        this._warnings.addAt(
          call,
          "hasRoles: unexpected arguments, use isAuthorized({ roles, mode }) of an injected AUTHORIZATION_SERVICE (mode is 'any' when omitted)"
        );
      }
    });
    if (requirements.every((requirement) => requirement === undefined)) return false;

    const region =
      statement.getFirstAncestor(
        (node) =>
          Node.isFunctionDeclaration(node) ||
          Node.isArrowFunction(node) ||
          Node.isFunctionExpression(node) ||
          Node.isMethodDeclaration(node) ||
          Node.isConstructorDeclaration(node)
      ) ?? this._file;
    const name = this._freeName(
      declaration.getName(),
      (candidate) =>
        isDeclaredAtTopLevel(this._file, candidate) ||
        region.getDescendantsOfKind(SyntaxKind.Identifier).some((identifier) => identifier.getText() === candidate)
    );
    const authorization = addImport(this._file, CORE, 'AUTHORIZATION_SERVICE');

    scope.insertStatements(
      scope.getStatements().indexOf(statement) + 1,
      `const ${name} = ${this._inject}(${authorization});`
    );

    group.forEach((call, index) => {
      const requirement = requirements[index];
      if (requirement !== undefined) {
        call.replaceWithText(`${name}.isAuthorized(${requirement})`);
      }
    });

    const used = scope
      .getDescendantsOfKind(SyntaxKind.Identifier)
      .some(
        (identifier) =>
          identifier.getText() === declaration.getName() &&
          isReference(identifier) &&
          identifier !== declaration.getNameNode()
      );
    if (!used && statement.getDeclarations().length === 1) statement.remove();

    return true;
  }

  /** The member of the class holding the authorization service, created next to the field of the authentication. */
  private _authorizationMember(cls: ClassDeclaration, field: PropertyDeclaration): string {
    const existingToken = localNameOf(this._file, CORE, 'AUTHORIZATION_SERVICE');
    const existing = cls
      .getProperties()
      .find((property) => existingToken && isInjectOf(property.getInitializer(), this._inject, existingToken));
    if (existing) return existing.getName();

    const token = addImport(this._file, CORE, 'AUTHORIZATION_SERVICE');
    const name = this._freeName(field.getName(), (candidate) => cls.getMember(candidate) !== undefined);

    cls.insertProperty(cls.getMembersWithComments().indexOf(field) + 1, {
      name,
      scope: field.hasScopeKeyword() ? field.getScope() : undefined,
      isReadonly: field.isReadonly(),
      initializer: `${this._inject}(${token})`,
    });

    return name;
  }

  /** What the member of the authentication is called, for the authorization. */
  private _freeName(authName: string, isTaken: (name: string) => boolean): string {
    const base = /auth/i.test(authName)
      ? authName.replace(/auth/i, (match) => (match.startsWith('A') ? 'Authorization' : 'authorization'))
      : `${authName.match(/^[_#]/)?.[0] ?? ''}authorization`;

    let name = base;
    for (let index = 2; isTaken(name); index++) name = `${base}${index}`;

    return name;
  }

  /** Whether nothing uses the field any more, and nothing outside the class can (it is not public). */
  private _isUnused(cls: ClassDeclaration, field: PropertyDeclaration, templates: Template[]): boolean {
    const name = field.getName();
    const isHidden =
      field.getScope() === 'private' ||
      field.getNameNode().getKind() === SyntaxKind.PrivateIdentifier ||
      (field.hasScopeKeyword() && field.getScope() === 'protected' && cls.getExtends() === undefined);
    if (!isHidden) return false;

    const usedInClass = cls
      .getDescendants()
      .filter(
        (node) =>
          (Node.isIdentifier(node) || Node.isPrivateIdentifier(node)) &&
          node.getText() === name &&
          node !== field.getNameNode()
      )
      .some((node) => {
        const parent = node.getParent();

        if (Node.isPropertyAccessExpression(parent) && parent.getNameNode() === node) {
          return Node.isThisExpression(parent.getExpression());
        }

        return Node.isPrivateIdentifier(node) || isReference(node as Identifier);
      });

    return !usedInClass && !templates.some((template) => usesMember(template.text, name.replace(/^#/, '')));
  }

  private _templatesOf(cls: ClassDeclaration): Template[] {
    const component = cls.getDecorator('Component')?.getArguments()[0];
    if (!Node.isObjectLiteralExpression(component)) return [];

    const templates: Template[] = [];
    const inline = component.getProperty('template');
    const url = component.getProperty('templateUrl');

    const inlineValue = Node.isPropertyAssignment(inline) ? inline.getInitializer() : undefined;
    if (isStringLiteral(inlineValue)) {
      templates.push({ kind: 'inline', literal: inlineValue, text: inlineValue.getLiteralValue() });
    }

    const urlValue = Node.isPropertyAssignment(url) ? url.getInitializer() : undefined;
    if (isStringLiteral(urlValue)) {
      const path = normalize(join(dirname(this._file.getFilePath().replace(/^\//, '')), urlValue.getLiteralValue()));
      const text = this._tree.exists(path) ? this._tree.read(path, 'utf-8') : null;

      if (text !== null) templates.push({ kind: 'file', path, text });
    }

    return templates;
  }

  private _writeTemplate(template: Template): void {
    if (template.kind === 'inline') template.literal.setLiteralValue(template.text);
    else this._tree.write(template.path, template.text);
  }

  private _warnTemplate(template: Template, position: number): void {
    const message =
      "hasRoles: unexpected arguments in the template, use isAuthorized({ roles, mode }) of an injected AUTHORIZATION_SERVICE (mode is 'any' when omitted)";

    if (template.kind === 'inline') this._warnings.addAt(template.literal, message);
    else this._warnings.add(template.path, template.text.slice(0, position).split('\n').length, message);
  }
}

function isHasRolesCall(call: CallExpression): boolean {
  const callee = call.getExpression();

  return Node.isPropertyAccessExpression(callee) && callee.getName() === 'hasRoles';
}

function receiverOf(call: CallExpression): Node | undefined {
  const callee = call.getExpression();

  return Node.isPropertyAccessExpression(callee) ? callee.getExpression() : undefined;
}

function unwrapReceiver(node: Node | undefined): Node | undefined {
  let current = node;
  while (Node.isParenthesizedExpression(current) || Node.isNonNullExpression(current)) {
    current = current.getExpression();
  }

  return current;
}

/** Whether an expression is `inject(<token>)`. */
function isInjectOf(node: Node | undefined, inject: string, token: string): boolean {
  const call = unwrapReceiver(node);

  return (
    Node.isCallExpression(call) &&
    call.getExpression().getText() === inject &&
    call.getArguments().length === 1 &&
    call.getArguments()[0].getText() === token
  );
}

function isDeclaredAtTopLevel(file: SourceFile, name: string): boolean {
  return (
    isNameTaken(file, name) &&
    [
      ...file.getVariableDeclarations().map((item) => item.getName()),
      ...file.getFunctions().map((item) => item.getName()),
      ...file.getClasses().map((item) => item.getName()),
      ...file
        .getImportDeclarations()
        .flatMap((item) => item.getNamedImports().map((named) => named.getAliasNode()?.getText() ?? named.getName())),
    ].includes(name)
  );
}

/** The variable an identifier refers to, when it is declared with `const x = ...` in an enclosing block. */
function findVariable(identifier: Identifier): VariableDeclaration | undefined {
  const name = identifier.getText();

  for (let node: Node | undefined = identifier.getParent(); node; node = node.getParent()) {
    if (Node.isParametered(node) && node.getParameters().some((parameter) => parameter.getName() === name)) {
      return undefined;
    }

    if (Node.isStatemented(node)) {
      for (const statement of node.getVariableStatements()) {
        const declaration = statement.getDeclarations().find((item) => item.getName() === name);
        if (declaration) return declaration;
      }
    }
  }

  return undefined;
}
