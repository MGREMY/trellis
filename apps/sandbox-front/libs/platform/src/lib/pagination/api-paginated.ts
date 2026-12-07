import { PaginationRequest, PaginationResponse } from './pagination.model';

import { Paginated, paginated } from '@mgremy/core';

import { Observable } from 'rxjs';

/**
 * Creates a list following the pagination format of the API. Must run in an injection context.
 *
 * @param load - Loads a page, with the data-access of the module
 *
 * @example
  protected readonly blogs = apiPaginated((request) => this._blogsApi.list(request, this._onError));
 */
export function apiPaginated<T>(
  load: (request: PaginationRequest<T>) => Observable<PaginationResponse<T>>
): Paginated<T> {
  return paginated<PaginationRequest<T>, PaginationResponse<T>, T>({
    stream: ({ params }) => load(params),
    toParams: ({ page, pageSize, sort }) => ({
      pageNumber: page,
      pageSize,
      sortRequests: sort.map(({ key, direction }) => ({
        propertyName: key as keyof T,
        isDescending: direction === 'desc',
      })),
    }),
    toPage: ({ data, totalPages }) => ({ items: data, totalPages }),
  });
}
