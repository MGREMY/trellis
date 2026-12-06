import { createMgConfig } from '@mgremy/ng-primitives';
import { combobox, type ComboboxVariant } from '@mgremy/styles';
import { injectComboboxState, NgpCombobox, provideComboboxState } from 'ng-primitives/combobox';
import { ChangeFn, provideValueAccessor, TouchedFn } from 'ng-primitives/utils';

import { computed, Directive, input } from '@angular/core';
import { ControlValueAccessor } from '@angular/forms';

/** Default values of the combobox inputs, overridable through the application config */
export type MgComboboxConfig = {
  variant: ComboboxVariant;
};

/** Provides and injects the combobox config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgComboboxConfig, injectMgComboboxConfig] = createMgConfig<MgComboboxConfig>(
  'combobox',
  {
    variant: 'default',
  }
);

/** Root of the combobox: an input with a list of options to pick from, usable with Angular forms */
@Directive({
  selector: '[mgCombobox]',
  providers: [provideComboboxState(), provideValueAccessor(MgCombobox)],
  host: {
    'data-mg-slot': 'combobox',
    '[class]': 'classes()',
    '(focusout)': 'onTouchedFn?.()',
  },
  hostDirectives: [
    {
      directive: NgpCombobox,
      inputs: [
        'ngpComboboxValue:mgComboboxValue',
        'ngpComboboxMultiple:mgComboboxMultiple',
        'ngpComboboxDisabled:mgComboboxDisabled',
        'ngpComboboxAllowDeselect:mgComboboxAllowDeselect',
        'ngpComboboxCompareWith:mgComboboxCompareWith',
        'ngpComboboxDropdownPlacement:mgComboboxDropdownPlacement',
        'ngpComboboxDropdownContainer:mgComboboxDropdownContainer',
        'ngpComboboxDropdownFlip:mgComboboxDropdownFlip',
        'ngpComboboxDropdownOffset:mgComboboxDropdownOffset',
        'ngpComboboxScrollToOption:mgComboboxScrollToOption',
        'ngpComboboxOptions:mgComboboxOptions',
      ],
      outputs: [
        'ngpComboboxValueChange:mgComboboxValueChange',
        'ngpComboboxOpenChange:mgComboboxOpenChange',
      ],
    },
  ],
  exportAs: 'mgCombobox',
})
export class MgCombobox<T> implements ControlValueAccessor {
  readonly config = injectMgComboboxConfig();
  readonly state = injectComboboxState();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<ComboboxVariant>(this.config.variant);

  protected readonly classes = computed(() => combobox({ variant: this.variant() }));

  protected onChangeFn?: ChangeFn<T>;
  protected onTouchedFn?: TouchedFn;

  constructor() {
    this.state()
      .valueChange // TODO : pipe(takeUntilDestroyed())
      .subscribe((value) => this.onChangeFn?.(value));
  }

  /** Sets the value of the control from the Angular form. */
  writeValue(value: T): void {
    this.state().value.set(value);
  }

  /** Registers the callback to call when the value changes. */
  registerOnChange(fn: ChangeFn<T>): void {
    this.onChangeFn = fn;
  }

  /** Registers the callback to call when the control is touched. */
  registerOnTouched(fn: TouchedFn): void {
    this.onTouchedFn = fn;
  }

  /** Sets the disabled state of the control from the Angular form. */
  setDisabledState(value: boolean): void {
    this.state().disabled.set(value);
  }
}
