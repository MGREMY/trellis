import { load } from '../loader';
import { VisibleContribution } from './slots';

import {
  ComponentRef,
  Directive,
  effect,
  inject,
  input,
  reflectComponentType,
  Type,
  untracked,
  ViewContainerRef,
} from '@angular/core';

/**
 * Shows a contribution of a slot. Its component is loaded when the outlet is rendered, and its inputs follow the context.
 *
 * @example
  @for (tab of tabs(); track tab) {
    <ng-container [slotOutlet]="tab" [slotOutletContext]="{ blogId: blogId() }" />
  }
 */
@Directive({
  // eslint-disable-next-line @angular-eslint/directive-selector -- the name of the contract, like `ngTemplateOutlet`
  selector: '[slotOutlet]',
})
export class SlotOutlet<TContext extends object> {
  private readonly _container = inject(ViewContainerRef);

  private _rendered:
    | { ref: ComponentRef<unknown>; inputs: string[]; filled: Set<string> }
    | undefined;

  /** The contribution to show, given by `injectSlot` */
  readonly slotOutlet = input.required<VisibleContribution<TContext>>();

  /** What the page gives to the contribution */
  readonly slotOutletContext = input.required<NoInfer<TContext>>();

  constructor() {
    effect((onCleanup) => {
      const contribution = this.slotOutlet();
      let current = true;

      onCleanup(() => (current = false));
      untracked(() => void this._show(contribution, () => current));
    });

    effect(() => this._fillInputs(this.slotOutletContext()));
  }

  private async _show(
    contribution: VisibleContribution<TContext>,
    isCurrent: () => boolean
  ): Promise<void> {
    this._container.clear();
    this._rendered = undefined;

    try {
      const type = await load(contribution.component);

      if (isCurrent()) this._render(type);
    } catch (error) {
      console.error(`Slots: "${contribution.label}" cannot be shown`, error);
    }
  }

  private _render(type: Type<unknown>): void {
    this._rendered = {
      ref: this._container.createComponent(type),
      inputs: reflectComponentType(type)?.inputs.map(({ templateName }) => templateName) ?? [],
      filled: new Set(),
    };
    this._fillInputs(this.slotOutletContext());
  }

  private _fillInputs(context: TContext): void {
    if (!this._rendered) return;

    const { ref, inputs, filled } = this._rendered;
    const values = context as Record<string, unknown>;

    for (const name of inputs) {
      // An input that the context never had keeps its default value
      if (!(name in values) && !filled.has(name)) continue;

      filled.add(name);
      ref.setInput(name, values[name]);
    }
  }
}
