import { createMgConfig } from '@mgremy/ng-primitives';
import { input as inputRecipe, type InputVariant } from '@mgremy/styles';
import { injectInputState, NgpInput, provideInputState } from 'ng-primitives/input';

import { computed, Directive, input } from '@angular/core';

/** Default values of the input inputs, overridable through the application config */
export type MgInputConfig = {
  variant: InputVariant;
};

/** Provides and injects the input config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgInputConfig, injectMgInputConfig] = createMgConfig<MgInputConfig>('input', {
  variant: 'default',
});

/**
 * A text field, on a native `<input>`.
 * @playground disabled
 */
@Directive({
  selector: '[mgInput]',
  providers: [provideInputState()],
  host: {
    'data-mg-slot': 'input',
    '[class]': 'classes()',
  },
  hostDirectives: [{ directive: NgpInput, inputs: ['disabled'] }],
  exportAs: 'mgInput',
})
export class MgInput {
  readonly config = injectMgInputConfig();
  readonly state = injectInputState();

  /**
   * Color variant. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<InputVariant>(this.config.variant);

  protected readonly classes = computed(() => inputRecipe({ variant: this.variant() }));
}
