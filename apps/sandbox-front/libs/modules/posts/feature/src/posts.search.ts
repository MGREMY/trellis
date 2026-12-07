import { SearchContext, SearchProvider, SearchResult } from '@mgremy/core/modules';

import { Injectable } from '@angular/core';
import { FilterRequestLogic, FilterRequestOperator } from '@sandbox/platform';
import { PostsApi } from '@sandbox/posts/data-access';
import { map, Observable } from 'rxjs';

/** Searches the posts by title, with the endpoint of the list */
@Injectable()
export class PostsSearchProvider implements SearchProvider {
  // Not injected: PostsApi is provided by the routes of the module, and the search runs outside of them
  private readonly _postsApi = new PostsApi();

  readonly label = 'posts.nav.title';

  search(query: string, { scope }: SearchContext): Observable<SearchResult[]> {
    return this._postsApi
      .list(
        {
          pageNumber: 1,
          pageSize: scope === 'global' ? 5 : 20,
          filterRequests: [
            {
              propertyName: 'title',
              filterOperator: FilterRequestOperator.Contains,
              filterLogic: FilterRequestLogic.And,
              value: query,
            },
          ],
        },
        // The search shows the failure in the group of the module
        () => 'handled'
      )
      .pipe(
        // A post has no page of its own: it is shown by its blog, which `requires` makes available
        map(({ data }) => data.map(({ blogId, title }) => ({ title, link: ['/blogs', blogId] })))
      );
  }
}
