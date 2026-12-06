import { APP_MODULES, AppModuleFeature } from './app-module';
import { ModuleClassLoader } from './module-class-loader';
import { ModuleRegistry } from './module-registry';

import { TRANSLATION_SERVICE } from '@mgremy/core';

import {
  EnvironmentProviders,
  inject,
  makeEnvironmentProviders,
  provideAppInitializer,
} from '@angular/core';

/**
 * Provides the modules of the application and finds the active ones (`GET /api/modules`) before it starts, once the user
 * is signed in. The application does not start when the list cannot be loaded, when two modules have the same id, or when
 * a module has translations without `provideTranslation()`. Requires `provideHttpClient()`.
 *
 * @param features - The modules of the build, one per module library
 * @returns The providers
 *
 * @example
  provideAppModules(withUsersModule(), withBlogsModule(), withPostsModule())
 */
export function provideAppModules(...features: AppModuleFeature[]): EnvironmentProviders {
  return makeEnvironmentProviders([
    features.map(({ module }) => ({ provide: APP_MODULES, multi: true, useValue: module })),
    ModuleRegistry,
    ModuleClassLoader,
    provideAppInitializer(async () => {
      const registry = inject(ModuleRegistry);
      const translated = registry.declared.filter((module) => module.translations);

      // Checked here and not in the registry: the translation service may depend on it through its sources
      if (translated.length > 0 && !inject(TRANSLATION_SERVICE, { optional: true })) {
        const ids = translated.map((module) => module.id).join(', ');
        throw new Error(`Modules: provideTranslation() is missing, needed by ${ids}`);
      }

      await registry.whenReady();
    }),
  ]);
}
