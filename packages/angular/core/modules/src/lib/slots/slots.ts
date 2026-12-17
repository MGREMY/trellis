import { byOrder } from '../by-order';
import { Loader } from '../loader';
import { ModuleRegistry } from '../registry/module-registry';

import { Slot } from '@mgremy/core/models';

import { computed, inject, Signal, Type } from '@angular/core';

declare const contributionContext: unique symbol;

/** A contribution that the user can see, to give to `slotOutlet`. */
export interface VisibleContribution<TContext extends object> {
  /** Translation key */
  readonly label: string;
  /** Loads the component: the default export of the file, or the component itself */
  readonly component: Loader<Type<unknown>>;
  /** Carries the type of the context; never set */
  readonly [contributionContext]?: (context: TContext) => TContext;
}

/**
 * Injects what the active modules add to a slot and the user can see, sorted by `order`.
 *
 * @param slot - The slot, created by `defineSlot`
 * @returns The contributions, to show with `slotOutlet`
 *
 * @example
  protected readonly tabs = injectSlot(BLOG_DETAIL_TABS);
 */
export function injectSlot<TContext extends object>(
  slot: Slot<TContext>
): Signal<readonly VisibleContribution<TContext>[]> {
  const registry = inject(ModuleRegistry);

  return computed(() =>
    registry
      .accessible()
      .flatMap((module) => module.slots ?? [])
      .filter(
        (contribution) =>
          contribution.slot === slot.id && registry.isAuthorized(contribution.requirement)
      )
      .sort(byOrder)
  );
}
