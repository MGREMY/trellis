import { blogsErrorHandler } from '../blogs.error-handler';

import { MgLoader } from '@mgremy/ng-primitives-extended/loader';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { BlogsApi } from '@sandbox/blogs/data-access';

/** Titles of the posts of a blog. Its route only exists when the optional module `posts` is active */
@Component({
  selector: 'app-blog-summary-page',
  imports: [MgLoader, TranslatePipe],
  template: `
    <h1 class="mb-4 text-2xl font-semibold">{{ 'blogs.summary.title' | translate }}</h1>
    @if (posts.hasValue()) {
      <ol class="list-decimal pl-6">
        @for (post of posts.value(); track post.id) {
          <li>{{ post.title }}</li>
        } @empty {
          <li class="list-none">{{ 'blogs.summary.empty' | translate }}</li>
        }
      </ol>
    } @else if (posts.isLoading()) {
      <mg-loader />
    } @else {
      <p role="alert">{{ 'table.failed' | translate }}</p>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BlogSummaryPage {
  private readonly _blogsApi = inject(BlogsApi);
  private readonly _onError = blogsErrorHandler();

  readonly blogId = input.required<string>();

  protected readonly posts = rxResource({
    params: () => this.blogId(),
    stream: ({ params }) => this._blogsApi.getPosts(params, this._onError),
  });
}
