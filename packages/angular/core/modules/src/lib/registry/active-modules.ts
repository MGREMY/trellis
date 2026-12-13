import { ActiveModules, ModuleRegistry } from './module-registry';

import { inject } from '@angular/core';

/**
 * Injects the active modules. Requires `provideAppModules()`.
 *
 * @returns The active modules
 *
 * @example
  private readonly _modules = injectActiveModules();
  protected readonly showPosts = computed(() => this._modules.isActive('posts'));
 */
export function injectActiveModules(): ActiveModules {
  return inject(ModuleRegistry);
}
