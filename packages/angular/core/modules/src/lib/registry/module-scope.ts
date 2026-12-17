import { load, Loader } from '../loader';
import { AppModule } from './app-module';

import {
  createEnvironmentInjector,
  EnvironmentInjector,
  Provider,
  ProviderToken,
  Type,
} from '@angular/core';

/** The services of a module and what tells them apart. */
export interface ModuleServices {
  /** Injector holding the `providers` of the module */
  readonly injector: EnvironmentInjector;
  /** Tokens of these providers, relayed on the route of the module */
  readonly tokens: readonly ProviderToken<unknown>[];
}

/**
 * What a module owns during one session: the injector of its services, created at its first use, and the classes it
 * loads on demand (search provider, notification handler), created in it. Destroyed when the session changes.
 */
export class ModuleScope {
  private readonly _classes = new Map<Loader<Type<unknown>>, Promise<unknown>>();
  private readonly _injectors: EnvironmentInjector[] = [];
  private _services: Promise<ModuleServices> | undefined;
  private _destroyed = false;

  constructor(
    private readonly _module: AppModule,
    private readonly _parent: EnvironmentInjector
  ) {}

  /**
   * Loads the `providers` of the module and creates their injector, once. A failure is not kept: the next call tries
   * again.
   *
   * @returns The injector and the tokens it provides
   */
  services(): Promise<ModuleServices> {
    if (!this._services) {
      const services = this._createServices();
      this._services = services;
      services.catch(() => {
        if (this._services === services) this._services = undefined;
      });
    }

    return this._services;
  }

  /**
   * Loads a class and creates its only instance, in a child of the injector of the services. A failure is not kept: the
   * next call tries again.
   *
   * @param loader - Loads the class; always the same function for a given class
   * @returns The instance
   */
  get<T>(loader: Loader<Type<T>>): Promise<T> {
    const existing = this._classes.get(loader) as Promise<T> | undefined;
    if (existing) return existing;

    const instance = this._createClass(loader);
    this._classes.set(loader, instance);
    instance.catch(() => this._classes.delete(loader));

    return instance;
  }

  /** Destroys the injectors, those still being created included, children first. */
  destroy(): void {
    this._destroyed = true;
    this._injectors.reverse().forEach((injector) => injector.destroy());
    this._injectors.length = 0;
  }

  private async _createServices(): Promise<ModuleServices> {
    const providers = this._module.providers ? await load(this._module.providers) : [];
    const injector = this._track(
      createEnvironmentInjector(providers, this._parent, `Module ${this._module.id}`)
    );

    return { injector, tokens: tokensOf(providers) };
  }

  private async _createClass<T>(loader: Loader<Type<T>>): Promise<T> {
    const [{ injector }, type] = await Promise.all([this.services(), load(loader)]);

    return this._track(createEnvironmentInjector([type], injector)).get(type);
  }

  // An injector created after the end of the session is destroyed at once: its `get` then fails
  private _track(injector: EnvironmentInjector): EnvironmentInjector {
    if (this._destroyed) injector.destroy();
    else this._injectors.push(injector);

    return injector;
  }
}

/**
 * Tokens of a list of providers, nested lists included. A `multi` provider is relayed as a whole, with the list of the
 * module only: the shared services of a module are not meant to be `multi`.
 */
function tokensOf(providers: readonly Provider[]): ProviderToken<unknown>[] {
  const tokens = (providers as unknown[])
    .flat(Infinity)
    .map((provider) =>
      typeof provider === 'function' ? provider : (provider as { provide: unknown }).provide
    );

  return [...new Set(tokens)] as ProviderToken<unknown>[];
}
