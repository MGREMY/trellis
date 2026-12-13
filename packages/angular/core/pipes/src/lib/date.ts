import { CURRENT_LOCALE } from '@mgremy/core';

import { DatePipe } from '@angular/common';
import { inject, Pipe, PipeTransform } from '@angular/core';

/**
 * `DatePipe` following the current locale (`CURRENT_LOCALE`): the language when translations are provided,
 * `LOCALE_ID` otherwise.
 *
 * Impure because the locale can change without the input changing; the `DatePipe` is only re-created when it
 * changes.
 */
@Pipe({
  name: 'localizedDate',
  pure: false,
})
export class LocalizedDatePipe implements PipeTransform {
  private readonly _locale = inject(CURRENT_LOCALE);
  private _datePipe: DatePipe | undefined;
  private _datePipeLocale: string | undefined;

  /**
   * Formats a date in the current locale.
   *
   * @param value - A `Date`, a number of milliseconds or an ISO 8601 string
   * @param format - Format of the `DatePipe`, `mediumDate` by default
   * @param timezone - Timezone of the `DatePipe`, the one of the browser by default
   * @returns The formatted date, `null` when `value` is `null`, `undefined` or empty
   */
  transform(
    value: Date | string | number | null | undefined,
    format?: string,
    timezone?: string
  ): string | null {
    const locale = this._locale();

    if (this._datePipe === undefined || this._datePipeLocale !== locale) {
      this._datePipe = new DatePipe(locale);
      this._datePipeLocale = locale;
    }

    return this._datePipe.transform(value, format, timezone);
  }
}
