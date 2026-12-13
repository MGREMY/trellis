import { byOrder } from '../by-order';
import { ModuleRegistry } from '../registry/module-registry';
import { NavItem } from './nav-item';

import { computed, inject, Signal } from '@angular/core';

/**
 * Injects the navigation: the entries of the active modules that the user can see, sorted by `order` at each level. A group
 * without any visible entry is removed.
 *
 * @returns The entries of the first level, of every section
 *
 * @example
  protected readonly nav = injectNav();
 */
export function injectNav(): Signal<readonly NavItem[]> {
  const registry = inject(ModuleRegistry);

  const visible = (items: readonly NavItem[]): NavItem[] =>
    items
      .filter((item) => registry.isAuthorized(item.requirement))
      .map((item) => (item.children ? { ...item, children: visible(item.children) } : item))
      .filter((item) => item.path !== undefined || !!item.children?.length)
      .sort(byOrder);

  return computed(() => visible(registry.accessible().flatMap((module) => module.nav ?? [])));
}
