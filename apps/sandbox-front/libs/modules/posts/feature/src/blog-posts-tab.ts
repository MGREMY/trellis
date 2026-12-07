import { postsErrorHandler } from './posts.error-handler';

import { LocalizedDatePipe } from '@mgremy/core/pipes';
import { MgLoader } from '@mgremy/ng-primitives-extended/loader';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { PostsApi } from '@sandbox/posts/data-access';

/** Posts of a blog, a tab that the module adds to the page of the blog */
@Component({
  selector: 'app-blog-posts-tab',
  imports: [LocalizedDatePipe, MgLoader, TranslatePipe],
  template: `
    @if (posts.hasValue()) {
      <ul class="flex flex-col gap-2">
        @for (post of posts.value(); track post.id) {
          <li>
            {{ post.title }}
            <span class="text-sm text-neutral-500 dark:text-neutral-400">{{
              (post.publishedAt | localizedDate) ?? ('posts.fields.draft' | translate)
            }}</span>
          </li>
        } @empty {
          <li>{{ 'posts.tab.empty' | translate }}</li>
        }
      </ul>
    } @else if (posts.isLoading()) {
      <mg-loader />
    } @else {
      <p role="alert">{{ 'posts.tab.failed' | translate }}</p>
    }
  `,
  // Rendered by a page of another module, which does not have the providers of the routes of this one
  providers: [PostsApi],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BlogPostsTab {
  private readonly _postsApi = inject(PostsApi);
  private readonly _onError = postsErrorHandler();

  readonly blogId = input.required<string>();

  protected readonly posts = rxResource({
    params: () => this.blogId(),
    stream: ({ params }) => this._postsApi.listByBlog(params, this._onError),
  });
}
