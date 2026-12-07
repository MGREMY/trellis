import {
  addImport,
  CORE,
  CORE_TRANSLATION,
  isNameTaken,
  localNameOf,
  namedImports,
  referencesTo,
  removeImport,
  removeUnusedImports,
} from './imports';
import { isStringLiteral, readProperties } from './literals';
import { type PlatformOptions } from './platform-file';

import { ArrayLiteralExpression, CallExpression, Expression, Node, SourceFile, SyntaxKind } from 'ts-morph';

const HTTP = '@angular/common/http';
const OLD_CALLS = [
  'provideAuthConfig',
  'provideConfig',
  'provideEnvironmentConfig',
  'provideTranslationConfig',
] as const;

/** Why the application configuration cannot be rewritten. */
export class Unsupported {
  constructor(
    readonly node: Node,
    readonly reason: string
  ) {}
}

/** What is to be done in the application configuration, validated before anything changes. */
export interface AppConfigPlan {
  /** What the platform file is made of */
  platform: PlatformOptions;
  /** Rewrites the application configuration, given the names the platform file exports */
  apply(): void;
}

/**
 * Reads the application configuration of 0.25 (`provideConfig`, `provideEnvironmentConfig`, `provideAuthConfig`,
 * `provideTranslationConfig`) and prepares its rewrite. Nothing changes when it cannot be rewritten as a whole.
 *
 * @param file - The file holding the `ApplicationConfig`
 * @returns The plan, `Unsupported` with the reason, or `undefined` when the file is not an application configuration
 */
export function planAppConfig(file: SourceFile): AppConfigPlan | Unsupported | undefined {
  const calls = Object.fromEntries(
    OLD_CALLS.map((name) => [name, callsOf(file, localNameOf(file, CORE, name))])
  ) as Record<(typeof OLD_CALLS)[number], CallExpression[]>;

  if (OLD_CALLS.every((name) => calls[name].length === 0)) return undefined;

  const first = OLD_CALLS.flatMap((name) => calls[name])[0];
  const fail = (node: Node, reason: string) => new Unsupported(node, reason);

  for (const name of OLD_CALLS) {
    if (calls[name].length > 1) return fail(calls[name][1], `${name} is called twice`);
    if (calls[name].some((call) => !Node.isArrayLiteralExpression(call.getParent()))) {
      return fail(calls[name][0], `${name} is not an element of the providers array`);
    }
  }

  const [environmentCall] = calls.provideEnvironmentConfig;
  const [configCall] = calls.provideConfig;
  const [authCall] = calls.provideAuthConfig;
  const [translationCall] = calls.provideTranslationConfig;

  if (!environmentCall || !configCall) {
    return fail(first, 'provideEnvironmentConfig and provideConfig must both be called');
  }

  const environment = readEnvironment(file, environmentCall);
  if (environment instanceof Unsupported) return environment;
  if (configCall.getArguments().length > 0) {
    return fail(configCall, 'provideConfig has options (a custom service), which 0.26 no longer has');
  }

  const endpoints = authCall ? readEndpoints(authCall) : {};
  if (endpoints instanceof Unsupported) return endpoints;

  const translation = translationCall ? readTranslation(translationCall) : undefined;
  if (translation instanceof Unsupported) return translation;

  const http = authCall ? planHttpClient(file) : undefined;
  if (http instanceof Unsupported) return http;

  const introduced = [
    ['injectConfig', first],
    ['provideAuth', authCall],
    ['provideAuthorization', authCall],
    ['provideTranslation', translationCall],
    ['httpSource', translationCall],
  ] as const;
  for (const [name, call] of introduced) {
    if (call && isNameTaken(file, name)) return fail(call, `the name ${name} is already used in this file`);
  }

  return {
    platform: { environment: environment.specifier, auth: authCall !== undefined, endpoints },
    apply: () => {
      const platformNames: string[] = ['injectConfig'];

      // Replacing a call forgets the others: the positions are read first
      const arrayOf = (call: CallExpression) => call.getParent() as ArrayLiteralExpression;

      if (translationCall && translation) {
        const languages =
          translation.languages ??
          `[{ code: 'en-US', locale: ${addLocale(file, 'en')} }, { code: 'fr-FR', locale: ${addLocale(file, 'fr')} }]`;
        const source = `httpSource(${translation.path ?? ''})`;

        translationCall.replaceWithText(
          `provideTranslation(() => ({ languages: ${languages}, defaultLanguage: injectConfig().defaultLanguage, sources: [${source}] }))`
        );
        addImport(file, CORE_TRANSLATION, 'provideTranslation');
        addImport(file, CORE_TRANSLATION, 'httpSource');
      }

      if (authCall) {
        const array = arrayOf(authCall);
        const index = array.getElements().indexOf(authCall);

        authCall.replaceWithText('provideAuth()');
        array.insertElement(index + 1, 'provideAuthorization()');
        platformNames.push('provideAuth', 'provideAuthorization');
        http?.apply();
      }

      arrayOf(configCall).removeElement(configCall);
      arrayOf(environmentCall).removeElement(environmentCall);

      environment.declaration.remove();
      for (const item of namedImports(file, CORE)) {
        if ((OLD_CALLS as readonly string[]).includes(item.imported)) removeImport(item);
      }

      file.addImportDeclaration({ moduleSpecifier: './platform', namedImports: platformNames.sort() });
      removeUnusedImports(file, HTTP, ['withXsrfConfiguration']);
    },
  };
}

function callsOf(file: SourceFile, name: string | undefined): CallExpression[] {
  if (name === undefined) return [];

  return file.getDescendantsOfKind(SyntaxKind.CallExpression).filter((call) => call.getExpression().getText() === name);
}

function addLocale(file: SourceFile, language: 'en' | 'fr'): string {
  const name = `locale${language === 'en' ? 'En' : 'Fr'}`;
  const module = `@angular/common/locales/${language}`;

  const existing = file.getImportDeclaration(module)?.getDefaultImport();
  if (existing) return existing.getText();

  file.addImportDeclaration({ moduleSpecifier: module, defaultImport: name });
  return name;
}

/** `provideEnvironmentConfig({ value: environment })`, with `environment` imported from a relative module. */
function readEnvironment(file: SourceFile, call: CallExpression) {
  const [options] = call.getArguments();
  const properties = Node.isObjectLiteralExpression(options) ? readProperties(options) : undefined;
  const value = properties?.size === 1 ? properties.get('value') : undefined;

  if (!Node.isIdentifier(value)) {
    return new Unsupported(call, 'provideEnvironmentConfig is not called with { value: environment }');
  }

  const declaration = file
    .getImportDeclarations()
    .find((item) =>
      item.getNamedImports().some((named) => (named.getAliasNode()?.getText() ?? named.getName()) === value.getText())
    );
  const specifier = declaration?.getModuleSpecifierValue();

  if (!declaration || !specifier?.startsWith('.')) {
    return new Unsupported(call, `${value.getText()} is not imported from a relative module`);
  }
  if (referencesTo(file, value.getText()).length > 1) {
    return new Unsupported(call, `${value.getText()} is used elsewhere in the file`);
  }
  if (declaration.getNamedImports().length > 1) {
    return new Unsupported(declaration, `${value.getText()} is imported with other names`);
  }

  return { declaration, specifier };
}

/** `provideAuthConfig({ userUrl, loginUrl })` with string literals only. */
function readEndpoints(call: CallExpression): { userUrl?: string; loginUrl?: string } | Unsupported {
  const [options] = call.getArguments();
  if (options === undefined) return {};

  const properties = Node.isObjectLiteralExpression(options) ? readProperties(options) : undefined;
  const unsupported = new Unsupported(
    call,
    'provideAuthConfig has other options than literal userUrl and loginUrl (a custom service for instance), see createAuth({ client, service })'
  );
  if (!properties) return unsupported;

  const result: { userUrl?: string; loginUrl?: string } = {};
  for (const [key, value] of properties) {
    if ((key !== 'userUrl' && key !== 'loginUrl') || !isStringLiteral(value)) return unsupported;
    result[key] = value.getText();
  }

  return result;
}

/** `provideTranslationConfig({ languages, path })`: the languages as they are, the path as a string literal. */
function readTranslation(
  call: CallExpression
): { languages: string | undefined; path: string | undefined } | Unsupported {
  const [options] = call.getArguments();
  if (options === undefined) return { languages: undefined, path: undefined };

  const properties = Node.isObjectLiteralExpression(options) ? readProperties(options) : undefined;
  const languages = properties?.get('languages');
  const path = properties?.get('path');

  if (!properties || [...properties.keys()].some((key) => key !== 'languages' && key !== 'path')) {
    return new Unsupported(
      call,
      'provideTranslationConfig has other options than languages and path (a custom service for instance), see provideTranslation({ service })'
    );
  }
  if (path !== undefined && !isStringLiteral(path)) {
    return new Unsupported(call, 'provideTranslationConfig has a path that is not a string literal');
  }

  return { languages: languages?.getText(), path: path?.getText() };
}

/** Adds `bffInterceptor` to the interceptors of `provideHttpClient`, and drops the default anti-forgery names. */
function planHttpClient(file: SourceFile): { apply(): void } | Unsupported | undefined {
  const calls = callsOf(file, localNameOf(file, HTTP, 'provideHttpClient'));
  if (calls.length !== 1) {
    return new Unsupported(
      file,
      'provideHttpClient is not called once: add bffInterceptor to its interceptors, withInterceptors([bffInterceptor])'
    );
  }

  const [client] = calls;
  const interceptors = callsOf(file, localNameOf(file, HTTP, 'withInterceptors')).find(
    (call) => call.getParent() === client
  );
  const list = interceptors?.getArguments()[0];

  if (interceptors && !Node.isArrayLiteralExpression(list)) {
    return new Unsupported(interceptors, 'withInterceptors is not given an array literal: add bffInterceptor to it');
  }

  const xsrf = callsOf(file, localNameOf(file, HTTP, 'withXsrfConfiguration')).find(
    (call) => call.getParent() === client
  );
  const xsrfOptions = xsrf?.getArguments()[0];
  const xsrfValues = Node.isObjectLiteralExpression(xsrfOptions) ? readProperties(xsrfOptions) : undefined;
  const isDefaultXsrf =
    xsrfValues?.size === 2 &&
    valueOf(xsrfValues.get('headerName')) === 'X-XSRF-TOKEN' &&
    valueOf(xsrfValues.get('cookieName')) === 'XSRF-TOKEN';

  return {
    apply: () => {
      const interceptor = addImport(file, CORE, 'bffInterceptor');

      if (xsrf && isDefaultXsrf) client.removeArgument(xsrf);

      if (Node.isArrayLiteralExpression(list)) {
        if (!list.getElements().some((element) => element.getText() === interceptor)) list.addElement(interceptor);
      } else {
        client.addArgument(`${addImport(file, HTTP, 'withInterceptors')}([${interceptor}])`);
      }
    },
  };
}

function valueOf(expression: Expression | undefined): string | undefined {
  return isStringLiteral(expression) ? expression.getLiteralValue() : undefined;
}
