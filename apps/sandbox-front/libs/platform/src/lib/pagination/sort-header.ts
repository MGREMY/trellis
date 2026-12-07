import { Paginated } from '@mgremy/core';

import { NgIcon, provideIcons } from '@ng-icons/core';
import { heroArrowDownMini, heroArrowUpMini } from '@ng-icons/heroicons/mini';

import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/**
 * Header of a column that sorts a list: none, ascending, descending.
 *
 * @example
  <th appSortHeader="name" [list]="blogs">{{ 'blogs.fields.name' | translate }}</th>
 */
@Component({
  // eslint-disable-next-line @angular-eslint/component-selector -- a table only accepts a real <th>
  selector: 'th[appSortHeader]',
  imports: [NgIcon],
  template: `
    <button
      type="button"
      class="inline-flex cursor-pointer items-center gap-1"
      (click)="list().toggleSort(key())">
      <ng-content />
      @if (direction(); as direction) {
        <ng-icon
          aria-hidden="true"
          [name]="direction === 'asc' ? 'heroArrowUpMini' : 'heroArrowDownMini'" />
      }
    </button>
  `,
  providers: [provideIcons({ heroArrowDownMini, heroArrowUpMini })],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    scope: 'col',
    '[attr.aria-sort]': 'ariaSort()',
  },
})
export class SortHeader {
  /** Property sorted by the column */
  readonly key = input.required<string>({ alias: 'appSortHeader' });
  readonly list = input.required<Paginated<unknown>>();

  protected readonly direction = computed(
    () =>
      this.list()
        .sort()
        .find(({ key }) => key === this.key())?.direction
  );

  protected readonly ariaSort = computed(() => {
    const direction = this.direction();

    if (!direction) return 'none';

    return direction === 'asc' ? 'ascending' : 'descending';
  });
}
