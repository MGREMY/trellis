import { SearchContext, SearchProvider, SearchResult } from '@mgremy/core/modules';

import { Injectable } from '@angular/core';
import { BlogsApi } from '@sandbox/blogs/data-access';
import { FilterRequestLogic, FilterRequestOperator } from '@sandbox/platform';
import { map, Observable } from 'rxjs';

/** Searches the blogs by name, with the endpoint of the list */
@Injectable()
export class BlogsSearchProvider implements SearchProvider {
  // Not injected: BlogsApi is provided by the routes of the module, and the search runs outside of them
  private readonly _blogsApi = new BlogsApi();

  readonly label = 'blogs.nav.title';

  search(query: string, { scope }: SearchContext): Observable<SearchResult[]> {
    return this._blogsApi
      .list(
        {
          pageNumber: 1,
          pageSize: scope === 'global' ? 5 : 20,
          filterRequests: [
            {
              propertyName: 'name',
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
        map(({ data }) =>
          data.map(({ id, name, description }) => ({
            title: name,
            description: description ?? undefined,
            link: ['/blogs', id],
          }))
        )
      );
  }
}
