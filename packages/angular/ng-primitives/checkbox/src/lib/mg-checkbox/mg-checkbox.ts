import { createMgConfig } from '@mgremy/ng-primitives';
import { checkbox, type CheckboxSize, type CheckboxVariant } from '@mgremy/styles';
import { injectCheckboxState, NgpCheckbox, provideCheckboxState } from 'ng-primitives/checkbox';
import { ChangeFn, provideValueAccessor, TouchedFn } from 'ng-primitives/utils';

import { computed, Directive, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor } from '@angular/forms';

/** Default values of the checkbox inputs, overridable through the application config */
export type MgCheckboxConfig = {
  variant: CheckboxVariant;
  size: CheckboxSize;
};

/** Provides and injects the checkbox config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgCheckboxConfig, injectMgCheckboxConfig] = createMgConfig<MgCheckboxConfig>(
  'checkbox',
  { variant: 'default', size: 'md' }
);

/** Checkbox, usable with Angular forms */
@Directive({
  selector: '[mgCheckbox]',
  providers: [provideCheckboxState(), provideValueAccessor(MgCheckbox)],
  host: {
    'data-mg-slot': 'checkbox',
    '[class]': 'classes()',
    '(focusout)': 'onTouchedFn?.()',
  },
  hostDirectives: [
    {
      directive: NgpCheckbox,
      inputs: [
        'ngpCheckboxChecked:mgCheckboxChecked',
        'ngpCheckboxDefaultChecked:mgCheckboxDefaultChecked',
        'ngpCheckboxIndeterminate:mgCheckboxIndeterminate',
        'ngpCheckboxRequired:mgCheckboxRequired',
        'ngpCheckboxDisabled:mgCheckboxDisabled',
      ],
      outputs: [
        'ngpCheckboxCheckedChange:mgCheckboxCheckedChange',
        'ngpCheckboxIndeterminateChange:mgCheckboxIndeterminateChange',
      ],
    },
  ],
  exportAs: 'mgCheckbox',
})
export class MgCheckbox implements ControlValueAccessor {
  readonly config = injectMgCheckboxConfig();
  readonly state = injectCheckboxState();

  protected onChangeFn?: ChangeFn<boolean>;
  protected onTouchedFn?: TouchedFn;

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<CheckboxVariant>(this.config.variant);
  /**
   * Size of the component and of its parts. Defaults to the `size` of the application config.
   * @default 'md'
   */
  readonly size = input<CheckboxSize>(this.config.size);

  protected readonly classes = computed(() =>
    checkbox({ variant: this.variant(), size: this.size() })
  );

  constructor() {
    this.state()
      .checkedChange.pipe(takeUntilDestroyed())
      .subscribe((value) => this.onChangeFn?.(value));
  }

  /** Sets the value of the control from the Angular form. */
  writeValue(value: boolean): void {
    this.state().setChecked(value);
  }

  /** Registers the callback to call when the value changes. */
  registerOnChange(fn: ChangeFn<boolean>): void {
    this.onChangeFn = fn;
  }

  /** Registers the callback to call when the control is touched. */
  registerOnTouched(fn: TouchedFn): void {
    this.onTouchedFn = fn;
  }

  /** Sets the disabled state of the control from the Angular form. */
  setDisabledState(value: boolean): void {
    this.state().setDisabled(value);
  }
}
