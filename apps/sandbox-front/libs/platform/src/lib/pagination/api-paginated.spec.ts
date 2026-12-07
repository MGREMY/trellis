import { apiPaginated } from './api-paginated';
import { PaginationRequest, PaginationResponse } from './pagination.model';

import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

interface Item {
  name: string;
}

describe('apiPaginated', () => {
  it('follows the format of the API', async () => {
    const response: PaginationResponse<Item> = {
      pageNumber: 2,
      pageSize: 20,
      hasNextPage: true,
      hasPreviousPage: true,
      totalPages: 3,
      data: [{ name: 'a' }],
    };
    const load = vi.fn((request: PaginationRequest<Item>) =>
      of({ ...response, pageNumber: request.pageNumber })
    );
    const list = TestBed.runInInjectionContext(() => apiPaginated(load));

    list.page.set(2);
    list.toggleSort('name');
    list.toggleSort('name');

    await vi.waitFor(() => expect(list.items()).toEqual([{ name: 'a' }]));
    expect(list.totalPages()).toBe(3);
    expect(load).toHaveBeenLastCalledWith({
      pageNumber: 2,
      pageSize: 20,
      sortRequests: [{ propertyName: 'name', isDescending: true }],
    });
  });
});
