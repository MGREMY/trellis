import { Pipe, PipeTransform } from '@angular/core';

/**
 * Filters an array with a predicate: every matching item (`multiple`) or the first one (`single`).
 *
 * @example
  {{ items | arrayFilter: isActive : 'multiple' }}
  {{ items | arrayFilter: isSelected : 'single' }}
 */
@Pipe({
  name: 'arrayFilter',
})
export class ArrayFilterPipe<T> implements PipeTransform {
  /**
   * Returns every item matching `callback`.
   *
   * @param value - Items to filter
   * @param callback - Predicate an item must satisfy
   * @param mode - `multiple`
   * @returns The matching items
   */
  transform(value: T[], callback: (x: T) => boolean, mode: 'multiple'): T[];
  /**
   * Returns the first item matching `callback`.
   *
   * @param value - Items to search
   * @param callback - Predicate an item must satisfy
   * @param mode - `single`
   * @returns The first matching item, `undefined` when none matches
   */
  transform(value: T[], callback: (x: T) => boolean, mode: 'single'): T | undefined;
  transform(
    value: T[],
    callback: (x: T) => boolean,
    mode: 'multiple' | 'single'
  ): T | T[] | undefined {
    return mode === 'multiple' ? value.filter(callback) : value.find(callback);
  }
}
