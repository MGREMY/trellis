import { createMgConfig } from '@mgremy/ng-primitives';
import { colorPicker, type ColorPickerVariant } from '@mgremy/styles';
import {
  Color,
  injectColorPickerState,
  NgpColorPicker,
  provideColorPickerState,
} from 'ng-primitives/color';
import { ChangeFn, provideValueAccessor, TouchedFn } from 'ng-primitives/utils';

import { computed, Directive, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor } from '@angular/forms';

/** Default values of the color picker inputs, overridable through the application config */
export type MgColorPickerConfig = {
  variant: ColorPickerVariant;
};

/** Provides and injects the color picker config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgColorPickerConfig, injectMgColorPickerConfig] =
  createMgConfig<MgColorPickerConfig>('color-picker', {
    variant: 'default',
  });

/** Root of the color picker, usable with Angular forms */
@Directive({
  selector: '[mgColorPicker]',
  providers: [provideColorPickerState(), provideValueAccessor(MgColorPicker)],
  host: {
    'data-mg-slot': 'color-picker',
    '[class]': 'classes()',
    '(focusout)': 'onTouchedFn?.()',
  },
  hostDirectives: [
    {
      directive: NgpColorPicker,
      inputs: [
        'ngpColorPickerValue:mgColorPickerValue',
        'ngpColorPickerDefaultValue:mgColorPickerDefaultValue',
      ],
      outputs: ['ngpColorPickerValueChange:mgColorPickerValueChange'],
    },
  ],
  exportAs: 'mgColorPicker',
})
export class MgColorPicker implements ControlValueAccessor {
  readonly config = injectMgColorPickerConfig();
  readonly state = injectColorPickerState();

  protected onChangeFn?: ChangeFn<Color>;
  protected onTouchedFn?: TouchedFn;

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<ColorPickerVariant>(this.config.variant);

  protected readonly classes = computed(() => colorPicker({ variant: this.variant() }));

  constructor() {
    this.state()
      .valueChange.pipe(takeUntilDestroyed())
      .subscribe((value) => this.onChangeFn?.(value));
  }

  /** Sets the value of the control from the Angular form. */
  writeValue(value: Color | string): void {
    if (typeof value === 'string') this.state().setValue(Color.parse(value));
    else this.state().setValue(value);
  }

  /** Registers the callback to call when the value changes. */
  registerOnChange(fn: ChangeFn<Color>): void {
    this.onChangeFn = fn;
  }

  /** Registers the callback to call when the control is touched. */
  registerOnTouched(fn: TouchedFn): void {
    this.onTouchedFn = fn;
  }
}
