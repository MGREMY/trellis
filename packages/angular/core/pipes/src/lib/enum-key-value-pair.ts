import { Pipe, PipeTransform } from '@angular/core';

/** Lists the names and values of a numeric enum. */
@Pipe({
  name: 'enumKeyValuePair',
  pure: true,
})
export class EnumKeyValuePairPipe implements PipeTransform {
  /**
   * Returns the entries of a numeric enum.
   *
   * @param value - The enum object
   * @returns One `{ key, value }` pair per enum member
   */
  transform(value: object): { key: string; value: number }[] {
    return Object.entries(value)
      .filter(([, v]) => typeof v === 'number')
      .map(([k, v]) => ({ key: k, value: v }));
  }
}
