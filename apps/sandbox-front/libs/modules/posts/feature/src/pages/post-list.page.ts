import { postsErrorHandler } from '../posts.error-handler';

import { LocalizedDatePipe } from '@mgremy/core/pipes';
import { MgLoader } from '@mgremy/ng-primitives-extended/loader';
import { MgTable, MgTableBody, MgTableHeader } from '@mgremy/ng-primitives-extended/table';
import { MgButton } from '@mgremy/ng-primitives/button';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { apiPaginated, Pager, SortHeader } from '@sandbox/platform';
import { PostsApi } from '@sandbox/posts/data-access';

@Component({
  selector: 'app-post-list-page',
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
  templateUrl: './post-list.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PostListPage {
  private readonly _postsApi = inject(PostsApi);
  private readonly _onError = postsErrorHandler();

  protected readonly posts = apiPaginated((request) => this._postsApi.list(request, this._onError));

  // mgTable does not accept a readonly array
  protected readonly rows = computed(() => [...this.posts.items()]);
}
