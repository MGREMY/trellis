import {
  createEnvironmentInjector,
  EnvironmentInjector,
  inject,
  Injectable,
  Type,
} from '@angular/core';

/** Creates the classes that the modules load on demand (notification handlers, search providers). */
@Injectable()
export class ModuleClassLoader {
  private readonly _injector = inject(EnvironmentInjector);
  private readonly _instances = new Map<() => Promise<Type<unknown>>, Promise<unknown>>();

  /**
   * Loads a class and creates its only instance, kept for the next calls. A failure is not kept: the next call tries again.
   *
   * @param load - Loads the class; always the same function for a given class
   * @returns The instance
   */
  get<T>(load: () => Promise<Type<T>>): Promise<T> {
    const existing = this._instances.get(load) as Promise<T> | undefined;
    if (existing) return existing;

    const instance = this._create(load);
    this._instances.set(load, instance);
    instance.catch(() => this._instances.delete(load));

    return instance;
  }

  private async _create<T>(load: () => Promise<Type<T>>): Promise<T> {
    const type = await load();

    return createEnvironmentInjector([type], this._injector).get(type);
  }
}
