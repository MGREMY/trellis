import { Paginated } from '@mgremy/core';
import {
  MgPagination,
  MgPaginationButton,
  MgPaginationNext,
  MgPaginationPrevious,
} from '@mgremy/ng-primitives/pagination';

import { NgIcon, provideIcons } from '@ng-icons/core';
import { heroChevronLeftMini, heroChevronRightMini } from '@ng-icons/heroicons/mini';
import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';

/**
 * Pages of a list, hidden when there is only one.
 *
 * @example
  <app-pager [list]="blogs" />
 */
@Component({
  selector: 'app-pager',
  imports: [
    MgPagination,
    MgPaginationButton,
    MgPaginationNext,
    MgPaginationPrevious,
    NgIcon,
    TranslatePipe,
  ],
  templateUrl: './pager.html',
  providers: [provideIcons({ heroChevronLeftMini, heroChevronRightMini })],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Pager {
  readonly list = input.required<Paginated<unknown>>();

  // `totalPages` is 0 while a page loads: the buttons would disappear under the pointer at each click
  protected readonly pageCount = linkedSignal<{ loading: boolean; total: number }, number>({
    source: () => ({ loading: this.list().isLoading(), total: this.list().totalPages() }),
    computation: ({ loading, total }, previous) => (loading ? (previous?.value ?? 0) : total),
  });

  protected readonly pages = computed(() =>
    Array.from({ length: this.pageCount() }, (_, index) => index + 1)
  );
}
