import { MgDateRange } from '../mg-date-range';

import { createMgConfig } from '@mgremy/ng-primitives';
import { dateRangePicker, type DateRangePickerVariant } from '@mgremy/styles';
import {
  injectDateRangePickerState,
  NgpDateRangePicker,
  provideDateRangePickerState,
} from 'ng-primitives/date-picker';
import { ChangeFn, provideValueAccessor, TouchedFn } from 'ng-primitives/utils';

import { computed, Directive, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor } from '@angular/forms';

/** Default values of the date range picker inputs, overridable through the application config */
export type MgDateRangePickerConfig = {
  variant: DateRangePickerVariant;
};

/** Provides and injects the date range picker config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgDateRangePickerConfig, injectMgDateRangePickerConfig] =
  createMgConfig<MgDateRangePickerConfig>('date-range-picker', {
    variant: 'default',
  });

/** Root of the date range picker: a calendar to select a start and an end date, usable with Angular forms */
@Directive({
  selector: '[mgDateRangePicker]',
  providers: [provideDateRangePickerState(), provideValueAccessor(MgDateRangePicker)],
  host: {
    'data-mg-slot': 'date-range-picker',
    '[class]': 'classes()',
    '(focusout)': 'onTouchedFn?.()',
  },
  hostDirectives: [
    {
      directive: NgpDateRangePicker,
      inputs: [
        'ngpDateRangePickerMin:mgDateRangePickerMin',
        'ngpDateRangePickerMax:mgDateRangePickerMax',
        'ngpDateRangePickerDisabled:mgDateRangePickerDisabled',
        'ngpDateRangePickerDateDisabled:mgDateRangePickerDateDisabled',
        'ngpDateRangePickerFirstDayOfWeek:mgDateRangePickerFirstDayOfWeek',
        'ngpDateRangePickerStartDate:mgDateRangePickerStartDate',
        'ngpDateRangePickerDefaultStartDate:mgDateRangePickerDefaultStartDate',
        'ngpDateRangePickerEndDate:mgDateRangePickerEndDate',
        'ngpDateRangePickerDefaultEndDate:mgDateRangePickerDefaultEndDate',
        'ngpDateRangePickerFocusedDate:mgDateRangePickerFocusedDate',
        'ngpDateRangePickerDefaultFocusedDate:mgDateRangePickerDefaultFocusedDate',
      ],
      outputs: [
        'ngpDateRangePickerStartDateChange:mgDateRangePickerStartDateChange',
        'ngpDateRangePickerEndDateChange:mgDateRangePickerEndDateChange',
        'ngpDateRangePickerFocusedDateChange:mgDateRangePickerFocusedDateChange',
      ],
    },
  ],
  exportAs: 'mgDateRangePicker',
})
export class MgDateRangePicker<T = Date> implements ControlValueAccessor {
  readonly config = injectMgDateRangePickerConfig();
  readonly state = injectDateRangePickerState<T>();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<DateRangePickerVariant>(this.config.variant);

  protected readonly classes = computed(() => dateRangePicker({ variant: this.variant() }));

  protected onChangeFn?: ChangeFn<MgDateRange<T>>;
  protected onTouchedFn?: TouchedFn;

  constructor() {
    this.state()
      .startDateChange.pipe(takeUntilDestroyed())
      .subscribe((value) => this.onChangeFn?.({ start: value, end: this.state().endDate() }));

    this.state()
      .endDateChange.pipe(takeUntilDestroyed())
      .subscribe((value) => this.onChangeFn?.({ start: this.state().startDate(), end: value }));
  }

  /** Sets the value of the control from the Angular form. */
  writeValue(value: MgDateRange<T>): void {
    this.state().setStart(value.start);
    this.state().setEnd(value.end);
  }

  /** Registers the callback to call when the value changes. */
  registerOnChange(fn: ChangeFn<MgDateRange<T>>): void {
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
