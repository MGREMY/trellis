import { Loader } from '../loader';

import { Requirement } from '@mgremy/core/auth';
import { Slot } from '@mgremy/core/models';

import { InputSignalWithTransform, Type } from '@angular/core';

/** What a module adds to a slot. Created by `contribute`. */
export interface SlotContribution<TRequirement = Requirement> {
  /** Id of the slot */
  readonly slot: string;
  /** Translation key */
  readonly label: string;
  /** Position in the slot, the lowest first. Last when not set */
  readonly order?: number;
  /** What the user must have to see it, on top of the requirement of its module */
  readonly requirement?: TRequirement;
  /** Loads the component: the default export of the file, or the component itself */
  readonly component: Loader<Type<unknown>>;
}

/**
 * Names of the signal inputs of a component that the context of a slot cannot fill: the type is not the same, or the context
 * does not have it and the input does not accept `undefined`.
 */
export type UnfilledInputs<TComponent, TContext> = {
  // eslint-disable-next-line @typescript-eslint/no-explicit-any -- `unknown` does not match: the input is invariant
  [K in keyof TComponent]: TComponent[K] extends InputSignalWithTransform<any, infer TValue>
    ? (K extends keyof TContext ? TContext[K] : undefined) extends TValue
      ? never
      : K
    : never;
}[keyof TComponent];

/** Options of `contribute`. */
export interface ContributeOptions<TContext extends object, TComponent, TRequirement> {
  /** Translation key */
  label: string;
  /** Position in the slot, the lowest first. Last when not set */
  order?: number;
  /** What the user must have to see it, on top of the requirement of its module */
  requirement?: NoInfer<TRequirement>;
  /**
   * Loads the component: the default export of the file, or the component itself. Its inputs receive the properties of
   * the context that have the same name
   */
  component: Loader<Type<TComponent>> &
    ([UnfilledInputs<TComponent, TContext>] extends [never]
      ? unknown
      : { inputsNotFilledByTheSlot: UnfilledInputs<TComponent, TContext> });
}

/**
 * Adds a component to a slot of another module, in the `slots` of a module. Each input of the component must be in the
 * context of the slot, or accept `undefined`.
 *
 * @param slot - The slot, from the `model` library of the module that owns the page
 * @param options - Label, position, requirement and component
 * @returns The contribution
 *
 * @example
  slots: [
    contribute(BLOG_DETAIL_TABS, {
      label: 'posts.tab.title',
      order: 20,
      component: () => import('./blog-posts-tab'),
    }),
  ]
 */
export function contribute<TContext extends object, TComponent, TRequirement = Requirement>(
  slot: Slot<TContext>,
  options: ContributeOptions<TContext, TComponent, TRequirement>
): SlotContribution<TRequirement> {
  return { ...options, slot: slot.id };
}
