import { APP_MODULES, AppModule } from './app-module';
import { ACTIVE_MODULES_LOADER, ModuleRegistry } from './module-registry';

import { TRANSLATION_SERVICE } from '@mgremy/core';
import { MaybeAsync } from '@mgremy/core/utils';

import { HttpClient } from '@angular/common/http';
import {
  EnvironmentProviders,
  inject,
  makeEnvironmentProviders,
  provideAppInitializer,
} from '@angular/core';

/** Options of `provideAppModules`. */
export interface ProvideAppModulesOptions {
  /** The modules of the build, active or not: one descriptor per module library */
  modules: readonly AppModule[];
  /**
   * Loads the ids of the modules enabled on the back, `GET /api/modules` by default. Runs in an injection context, once
   * per session
   */
  activeModules?: () => MaybeAsync<readonly string[]>;
}

/**
 * Provides the modules of the application and finds the active ones before it starts, once the user is signed in. The
 * application does not start when the list cannot be loaded, when two modules have the same id, or when a module has
 * translations without `provideTranslation()`. Requires `provideHttpClient()` for the default `activeModules`.
 *
 * @param options - The modules of the build and how to load the enabled ones
 * @returns The providers
 *
 * @example
  provideAppModules({ modules: [USERS_MODULE, BLOGS_MODULE, POSTS_MODULE] })
 */
export function provideAppModules(options: ProvideAppModulesOptions): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: APP_MODULES, useValue: options.modules },
    {
      provide: ACTIVE_MODULES_LOADER,
      useValue:
        options.activeModules ?? (() => inject(HttpClient).get<readonly string[]>('/api/modules')),
    },
    ModuleRegistry,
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
