import { CORE, CORE_GUARDS, CORE_MODELS } from './imports';
import { Warnings } from './warnings';

import { SourceFile } from 'ts-morph';

const CONFIG = 'the configuration is a createConfig() of the application, read with its injectConfig()';
const TRANSLATION = 'use provideTranslation() of @mgremy/core/translation';
const AUTH = 'use createAuth() and its provideAuth()';
const APPLICATION =
  'it now belongs to the application: copy its definition (see the pagination models of the back) into it';
const PROBLEM = 'use ZProblemDetails and ProblemDetails of @mgremy/core/models';

/** What 0.26 removed from `@mgremy/core`, and what replaces it. */
const REMOVED_FROM_CORE: Record<string, string> = {
  AUTH_CONFIG: AUTH,
  AuthConfig: 'give the endpoints to bffClient({ userUrl, loginUrl }) in createAuth({ client })',
  provideAuthConfig: AUTH,
  CONFIG_SERVICE: `${CONFIG}; a library takes its values as options`,
  IConfigService: CONFIG,
  ConfigService: CONFIG,
  provideConfig: CONFIG,
  ENVIRONMENT_VALUE: CONFIG,
  IEnvironment: CONFIG,
  provideEnvironmentConfig: CONFIG,
  RUNTIME_CONFIG: CONFIG,
  RuntimeConfig: CONFIG,
  ZRuntimeConfig: CONFIG,
  loadRuntimeConfig: CONFIG,
  provideRuntimeConfig: CONFIG,
  TRANSLATION_LANGUAGES: TRANSLATION,
  TranslationLanguage: 'it is exported by @mgremy/core/translation',
  TranslationService: TRANSLATION,
  provideTranslationConfig: TRANSLATION,
  PaginationContainer: APPLICATION,
  paginationContainer: APPLICATION,
};

const REMOVED_FROM_MODELS: Record<string, string> = {
  ZProblemResponse: PROBLEM,
  ProblemResponse: PROBLEM,
  ZValidationError: PROBLEM,
  ValidationError: PROBLEM,
  FilterRequestOperator: APPLICATION,
  FilterRequestLogic: APPLICATION,
  FilterRequest: APPLICATION,
  SortRequest: APPLICATION,
  PaginationRequest: APPLICATION,
  PaginationResponse: APPLICATION,
  ZPaginationResponse: APPLICATION,
  PossibleFilter: APPLICATION,
  TableFilterOption: APPLICATION,
};

/**
 * Lists what a file still imports and 0.26 removed: the migration rewrote what it could, the rest is for the user.
 *
 * @param file - The file
 * @param warnings - Receives the imports to fix
 */
export function reportRemovedSymbols(file: SourceFile, warnings: Warnings): void {
  for (const declaration of file.getImportDeclarations()) {
    const module = declaration.getModuleSpecifierValue();

    if (module === CORE_GUARDS) {
      warnings.addAt(
        declaration,
        '@mgremy/core/guards no longer exists: use authenticatedGuard, anonymousGuard and authorizedGuard of @mgremy/core, in canMatch'
      );
      continue;
    }

    const removed = module === CORE ? REMOVED_FROM_CORE : module === CORE_MODELS ? REMOVED_FROM_MODELS : undefined;
    if (!removed) continue;

    for (const item of declaration.getNamedImports()) {
      const hint = Object.hasOwn(removed, item.getName()) ? removed[item.getName()] : undefined;
      if (hint !== undefined) warnings.addAt(item, `${item.getName()} no longer exists in ${module}: ${hint}`);
    }
  }
}
