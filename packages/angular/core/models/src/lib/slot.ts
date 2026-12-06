declare const slotContext: unique symbol;

/** A place of a page where other modules can add something. Created by `defineSlot`. */
export interface Slot<TContext extends object> {
  /** `<module>.<page>.<zone>`, for instance `blogs.detail.tabs` */
  readonly id: string;
  /** Carries the type of the context; never set */
  readonly [slotContext]?: (context: TContext) => TContext;
}

/**
 * Declares a slot, in the `model` library of the module that owns the page. The modules contribute to it with
 * `contribute()` and the page shows the contributions with `injectSlot()` (`@mgremy/core/modules`).
 *
 * @param id - `<module>.<page>.<zone>`
 * @returns The slot, typed by the context its page gives to the contributions
 *
 * @example
  export const BLOG_DETAIL_TABS = defineSlot<{ blogId: string }>('blogs.detail.tabs');
 */
export function defineSlot<TContext extends object>(id: string): Slot<TContext> {
  return { id };
}
