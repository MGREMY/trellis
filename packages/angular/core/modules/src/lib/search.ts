import { AppModule } from './app-module';
import { ModuleClassLoader } from './module-class-loader';
import { ModuleRegistry } from './module-registry';
import { SearchProvider } from './search-provider';

import { computed, inject, Signal } from '@angular/core';

/** A search provider and its module. */
export interface ModuleSearchProvider {
  /** Module that has the provider */
  readonly module: AppModule;
  /** Its only instance */
  readonly provider: SearchProvider;
}

/** The search providers that the user can use. */
export interface SearchProviders {
  /** Ids of the modules having a provider, known without loading it */
  readonly available: Signal<readonly string[]>;

  /**
   * Loads the providers. One that cannot be loaded is logged and left out, until the next call.
   *
   * @returns The providers whose requirement is met
   */
  load(): Promise<readonly ModuleSearchProvider[]>;
}

/**
 * Injects the search providers of the active modules, for the shell.
 *
 * @returns The modules that can be searched, and how to load their providers
 *
 * @example
  private readonly _search = injectSearchProviders();
  protected readonly canSearchHere = computed(() =>
    this._search.available().includes(this.currentModule()?.id ?? '')
  );
 */
export function injectSearchProviders(): SearchProviders {
  const registry = inject(ModuleRegistry);
  const loader = inject(ModuleClassLoader);
  const searchable = computed(() => registry.accessible().filter((module) => module.search));

  const loadProvider = async (module: AppModule): Promise<ModuleSearchProvider[]> => {
    if (!module.search) return [];

    try {
      const provider = await loader.get(module.search);

      return registry.isAuthorized(provider.requirement) ? [{ module, provider }] : [];
    } catch (error) {
      console.error(`Search: the provider of "${module.id}" cannot be loaded`, error);
      return [];
    }
  };

  return {
    available: computed(() => searchable().map((module) => module.id)),
    load: async () => {
      await registry.whenAccessReady();

      return (await Promise.all(searchable().map(loadProvider))).flat();
    },
  };
}
