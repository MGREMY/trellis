import { Pipe, PipeTransform } from '@angular/core';

/** Upper-cases the first letter of a string. */
@Pipe({
  name: 'firstLetterUpper',
})
export class FirstLetterUpperPipe implements PipeTransform {
  /**
   * Upper-cases the first letter of `value`.
   *
   * @param value - The text
   * @returns The text with its first letter in upper case, an empty string when `value` is empty, `null` or `undefined`
   */
  transform(value: string | null | undefined): string {
    if (!value) return '';

    return `${value.charAt(0).toUpperCase()}${value.slice(1)}`;
  }
}
