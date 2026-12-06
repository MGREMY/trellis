import { createMgConfig } from '@mgremy/ng-primitives';
import { formField, type FormFieldVariant } from '@mgremy/styles';
import {
  injectFormFieldState,
  NgpFormField,
  provideFormFieldState,
} from 'ng-primitives/form-field';

import { computed, Directive, input } from '@angular/core';

/** Default values of the form field inputs, overridable through the application config */
export type MgFormFieldConfig = {
  variant: FormFieldVariant;
};

/** Provides and injects the form field config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgFormFieldConfig, injectMgFormFieldConfig] =
  createMgConfig<MgFormFieldConfig>('form-field', { variant: 'default' });

/** Root of the form field: groups a control with its label, description and errors */
@Directive({
  selector: '[mgFormField]',
  providers: [provideFormFieldState()],
  host: {
    'data-mg-slot': 'form-field',
    '[class]': 'classes()',
  },
  hostDirectives: [NgpFormField],
  exportAs: 'mgFormField',
})
export class MgFormField {
  readonly config = injectMgFormFieldConfig();
  readonly state = injectFormFieldState();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<FormFieldVariant>(this.config.variant);

  protected readonly classes = computed(() => formField({ variant: this.variant() }));
}
