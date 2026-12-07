import { blogsErrorHandler } from '../blogs.error-handler';

import { injectActiveModules, injectSlot, SlotOutlet } from '@mgremy/core/modules';
import { LocalizedDatePipe } from '@mgremy/core/pipes';
import { MgLoader } from '@mgremy/ng-primitives-extended/loader';
import { MgButton } from '@mgremy/ng-primitives/button';
import { NgpTabButton, NgpTabList, NgpTabPanel, NgpTabset } from 'ng-primitives/tabs';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { BlogsApi } from '@sandbox/blogs/data-access';
import { BLOG_DETAIL_TABS } from '@sandbox/blogs/model';
import { injectAuthorization } from '@sandbox/platform';

/** A blog, and the tabs that the other modules add to it */
@Component({
  selector: 'app-blog-detail-page',
  imports: [
    LocalizedDatePipe,
    MgButton,
    MgLoader,
    NgpTabButton,
    NgpTabList,
    NgpTabPanel,
    NgpTabset,
    RouterLink,
    SlotOutlet,
    TranslatePipe,
  ],
  templateUrl: './blog-detail.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BlogDetailPage {
  private readonly _blogsApi = inject(BlogsApi);
  private readonly _authorization = injectAuthorization();
  private readonly _modules = injectActiveModules();
  private readonly _onError = blogsErrorHandler();

  readonly blogId = input.required<string>();

  protected readonly blog = rxResource({
    params: () => this.blogId(),
    stream: ({ params }) => this._blogsApi.getById(params, this._onError),
  });

  protected readonly tabs = injectSlot(BLOG_DETAIL_TABS);
  protected readonly openTab = signal<string | undefined>('overview');

  protected readonly canEdit = computed(() =>
    this._authorization.isAuthorized({ permissions: 'blogs:write' })
  );

  /** Same conditions as the route of the page it links to */
  protected readonly showPosts = computed(
    () =>
      this._modules.isActive('posts') &&
      this._authorization.isAuthorized({ permissions: 'posts:read' })
  );
}
