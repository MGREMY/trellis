import { createMgConfig } from '@mgremy/ng-primitives';
import { pagination, type PaginationVariant } from '@mgremy/styles';
import {
  injectPaginationState,
  NgpPagination,
  providePaginationState,
} from 'ng-primitives/pagination';
import { ChangeFn, provideValueAccessor, TouchedFn } from 'ng-primitives/utils';

import { computed, Directive, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor } from '@angular/forms';

/** Default values of the pagination inputs, overridable through the application config */
export type MgPaginationConfig = {
  variant: PaginationVariant;
};

/** Provides and injects the pagination config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgPaginationConfig, injectMgPaginationConfig] =
  createMgConfig<MgPaginationConfig>('pagination', { variant: 'default' });

/** Root of the pagination: navigation between pages, usable with Angular forms */
@Directive({
  selector: '[mgPagination]',
  providers: [providePaginationState(), provideValueAccessor(MgPagination)],
  host: {
    'data-mg-slot': 'pagination',
    '[class]': 'classes()',
    '(focusout)': 'onTouched?.()',
  },
  hostDirectives: [
    {
      directive: NgpPagination,
      inputs: [
        'ngpPaginationPage:mgPaginationPage',
        'ngpPaginationPageCount:mgPaginationPageCount',
        'ngpPaginationDisabled:mgPaginationDisabled',
      ],
      outputs: ['ngpPaginationPageChange:mgPaginationPageChange'],
    },
  ],
  exportAs: 'mgPagination',
})
export class MgPagination implements ControlValueAccessor {
  readonly config = injectMgPaginationConfig();
  readonly state = injectPaginationState();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<PaginationVariant>(this.config.variant);

  protected readonly classes = computed(() => pagination({ variant: this.variant() }));

  protected onChange?: ChangeFn<number>;
  protected onTouched?: TouchedFn;

  constructor() {
    this.state()
      .pageChange.pipe(takeUntilDestroyed())
      .subscribe((value) => this.onChange?.(value));
  }

  /** Sets the value of the control from the Angular form. */
  writeValue(value: number): void {
    this.state().page.set(value);
  }

  /** Registers the callback to call when the value changes. */
  registerOnChange(fn: ChangeFn<number>): void {
    this.onChange = fn;
  }

  /** Registers the callback to call when the control is touched. */
  registerOnTouched(fn: TouchedFn): void {
    this.onTouched = fn;
  }

  /** Sets the disabled state of the control from the Angular form. */
  setDisabledState(value: boolean): void {
    this.state().disabled.set(value);
  }
}
