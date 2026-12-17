import { AppModule } from '../registry/app-module';
import { ModuleRegistry } from '../registry/module-registry';

import { computed, inject, Signal } from '@angular/core';
import { PRIMARY_OUTLET, Router } from '@angular/router';

/**
 * Injects the module of the current page.
 *
 * @returns The active module the page belongs to, `undefined` on a page outside the modules
 *
 * @example
  protected readonly currentModule = injectCurrentModule();
 */
export function injectCurrentModule(): Signal<AppModule | undefined> {
  const router = inject(Router);
  const registry = inject(ModuleRegistry);

  return computed(() => {
    const url = router.lastSuccessfulNavigation()?.finalUrl;
    const id = url?.root.children[PRIMARY_OUTLET]?.segments[0]?.path;

    return registry.modules().find((module) => module.id === id);
  });
}
