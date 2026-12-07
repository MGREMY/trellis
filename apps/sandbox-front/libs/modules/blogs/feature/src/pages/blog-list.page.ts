import { blogsErrorHandler } from '../blogs.error-handler';

import { LocalizedDatePipe } from '@mgremy/core/pipes';
import { MgLoader } from '@mgremy/ng-primitives-extended/loader';
import { MgTable, MgTableBody, MgTableHeader } from '@mgremy/ng-primitives-extended/table';
import { MgButton } from '@mgremy/ng-primitives/button';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BlogsApi } from '@sandbox/blogs/data-access';
import { apiPaginated, Pager, SortHeader } from '@sandbox/platform';

@Component({
  selector: 'app-blog-list-page',
  imports: [
    LocalizedDatePipe,
    MgButton,
    MgLoader,
    MgTable,
    MgTableBody,
    MgTableHeader,
    Pager,
    RouterLink,
    SortHeader,
    TranslatePipe,
  ],
  templateUrl: './blog-list.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BlogListPage {
  private readonly _blogsApi = inject(BlogsApi);
  private readonly _onError = blogsErrorHandler();

  protected readonly blogs = apiPaginated((request) => this._blogsApi.list(request, this._onError));

  // mgTable does not accept a readonly array
  protected readonly rows = computed(() => [...this.blogs.items()]);
}
