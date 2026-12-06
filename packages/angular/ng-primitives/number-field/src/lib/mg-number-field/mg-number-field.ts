import { createMgConfig } from '@mgremy/ng-primitives';
import { numberField, type NumberFieldVariant } from '@mgremy/styles';
import {
  injectNumberFieldState,
  NgpNumberField,
  provideNumberFieldState,
} from 'ng-primitives/number-field';
import { ChangeFn, provideValueAccessor, TouchedFn } from 'ng-primitives/utils';

import { computed, Directive, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor } from '@angular/forms';

/** Default values of the number field inputs, overridable through the application config */
export type MgNumberFieldConfig = {
  variant: NumberFieldVariant;
};

/** Provides and injects the number field config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgNumberFieldConfig, injectMgNumberFieldConfig] =
  createMgConfig<MgNumberFieldConfig>('number-field', { variant: 'default' });

/** Root of the number field: an input with increment and decrement controls, usable with Angular forms */
@Directive({
  selector: '[mgNumberField]',
  providers: [provideNumberFieldState(), provideValueAccessor(MgNumberField)],
  host: {
    'data-mg-slot': 'number-field',
    '[class]': 'classes()',
    '(focusout)': 'onTouchedFn?.()',
  },
  hostDirectives: [
    {
      directive: NgpNumberField,
      inputs: [
        'ngpNumberFieldValue:mgNumberFieldValue',
        'ngpNumberFieldMin:mgNumberFieldMin',
        'ngpNumberFieldMax:mgNumberFieldMax',
        'ngpNumberFieldStep:mgNumberFieldStep',
        'ngpNumberFieldLargeStep:mgNumberFieldLargeStep',
        'ngpNumberFieldDisabled:mgNumberFieldDisabled',
        'ngpNumberFieldReadonly:mgNumberFieldReadonly',
      ],
      outputs: ['ngpNumberFieldValueChange:mgNumberFieldValueChange'],
    },
  ],
  exportAs: 'mgNumberField',
})
export class MgNumberField implements ControlValueAccessor {
  readonly config = injectMgNumberFieldConfig();
  readonly state = injectNumberFieldState();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<NumberFieldVariant>(this.config.variant);

  protected readonly classes = computed(() => numberField({ variant: this.variant() }));

  protected onChangeFn?: ChangeFn<number | null>;
  protected onTouchedFn?: TouchedFn;

  constructor() {
    this.state()
      .valueChange.pipe(takeUntilDestroyed())
      .subscribe((value) => this.onChangeFn?.(value));
  }

  /** Sets the value of the control from the Angular form. */
  writeValue(value: number | null): void {
    this.state().setValue(value);
  }

  /** Registers the callback to call when the value changes. */
  registerOnChange(fn: ChangeFn<number | null>): void {
    this.onChangeFn = fn;
  }

  /** Registers the callback to call when the control is touched. */
  registerOnTouched(fn: TouchedFn): void {
    this.onTouchedFn = fn;
  }

  /** Sets the disabled state of the control from the Angular form. */
  setDisabledState(isDisabled: boolean): void {
    this.state().setDisabled(isDisabled);
  }
}
