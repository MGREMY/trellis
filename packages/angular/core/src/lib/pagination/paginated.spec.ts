import { paginated } from './paginated';

import { ApplicationRef, resource } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Observable, of, throwError } from 'rxjs';

type Item = { id: number };
type Response = { data: Item[]; totalPages: number };
type Params = { page: number; pageSize: number; sort: string; q: string | undefined };

const response: Response = { data: [{ id: 1 }, { id: 2 }], totalPages: 3 };

const common = {
  toParams: ({
    page,
    pageSize,
    sort,
  }: {
    page: number;
    pageSize: number;
    sort: readonly { key: string; direction: string }[];
  }) => ({
    page,
    pageSize,
    sort: sort.map((s) => `${s.key}:${s.direction}`).join(','),
  }),
  toPage: (r: Response) => ({ items: r.data, totalPages: r.totalPages }),
};

const settle = () => TestBed.inject(ApplicationRef).whenStable();

describe('paginated', () => {
  describe('stream', () => {
    it('loads the first page with the default state', async () => {
      const stream = vi.fn<(options: { params: unknown }) => Observable<Response>>(() =>
        of(response)
      );
      const list = TestBed.runInInjectionContext(() => paginated({ ...common, stream }));

      expect(list.items()).toEqual([]);
      expect(list.totalPages()).toBe(0);

      await settle();

      expect(stream.mock.calls[0][0].params).toEqual({ page: 1, pageSize: 20, sort: '' });
      expect(list.items()).toEqual(response.data);
      expect(list.totalPages()).toBe(3);
      expect(list.isLoading()).toBe(false);
      expect(list.error()).toBeUndefined();
    });

    it('starts from the initial state', async () => {
      const stream = vi.fn<(options: { params: unknown }) => Observable<Response>>(() =>
        of(response)
      );
      const list = TestBed.runInInjectionContext(() =>
        paginated({
          ...common,
          stream,
          initial: { page: 4, pageSize: 5, sort: [{ key: 'a', direction: 'desc' }] },
        })
      );

      await settle();

      expect(list.page()).toBe(4);
      expect(stream.mock.calls[0][0].params).toEqual({ page: 4, pageSize: 5, sort: 'a:desc' });
    });

    it('reloads when the page, the size or the filters change', async () => {
      const stream = vi.fn<(options: { params: unknown }) => Observable<Response>>(() =>
        of(response)
      );
      const list = TestBed.runInInjectionContext(() =>
        paginated<Params, Response, Item, string | undefined>({
          stream,
          toParams: ({ page, pageSize, filters }) => ({ page, pageSize, sort: '', q: filters }),
          toPage: common.toPage,
        })
      );
      await settle();

      list.page.set(2);
      await settle();
      list.pageSize.set(50);
      await settle();
      list.filters.set('bob');
      await settle();

      expect(stream.mock.calls.map((c) => c[0].params)).toEqual([
        { page: 1, pageSize: 20, sort: '', q: undefined },
        { page: 2, pageSize: 20, sort: '', q: undefined },
        { page: 2, pageSize: 50, sort: '', q: undefined },
        { page: 2, pageSize: 50, sort: '', q: 'bob' },
      ]);
    });

    it('does not throw and falls back to empty values when loading fails', async () => {
      const list = TestBed.runInInjectionContext(() =>
        paginated({ ...common, stream: () => throwError(() => new Error('down')) })
      );

      await settle();

      expect(list.error()).toBeInstanceOf(Error);
      expect(() => list.items()).not.toThrow();
      expect(list.items()).toEqual([]);
      expect(list.totalPages()).toBe(0);
    });

    it('loads the current page again on reload', async () => {
      const stream = vi.fn<(options: { params: unknown }) => Observable<Response>>(() =>
        of(response)
      );
      const list = TestBed.runInInjectionContext(() => paginated({ ...common, stream }));
      await settle();

      list.reload();
      await settle();

      expect(stream).toHaveBeenCalledTimes(2);
    });
  });

  describe('loader', () => {
    it('loads with a promise and an abort signal', async () => {
      const loader = vi.fn<
        (options: { params: unknown; abortSignal: AbortSignal }) => Promise<Response>
      >(async () => response);
      const list = TestBed.runInInjectionContext(() => paginated({ ...common, loader }));

      await settle();

      expect(loader.mock.calls[0][0].abortSignal).toBeInstanceOf(AbortSignal);
      expect(list.items()).toEqual(response.data);
    });

    it('exposes the error of a rejected loader without throwing', async () => {
      const list = TestBed.runInInjectionContext(() =>
        paginated({
          ...common,
          loader: async (): Promise<Response> => {
            throw new Error('down');
          },
        })
      );

      await settle();

      expect(list.error()).toBeInstanceOf(Error);
      expect(list.items()).toEqual([]);
    });
  });

  describe('resource', () => {
    it('uses the resource built from the parameters', async () => {
      const seen: unknown[] = [];
      const list = TestBed.runInInjectionContext(() =>
        paginated({
          ...common,
          resource: (params) =>
            resource({
              params,
              loader: async ({ params: p }) => {
                seen.push(p);
                return response;
              },
            }),
        })
      );

      await settle();
      list.page.set(2);
      await settle();

      expect(seen).toEqual([
        { page: 1, pageSize: 20, sort: '' },
        { page: 2, pageSize: 20, sort: '' },
      ]);
      expect(list.totalPages()).toBe(3);
    });
  });

  describe('toggleSort', () => {
    it('cycles a column: none, ascending, descending, none', () => {
      const list = TestBed.runInInjectionContext(() =>
        paginated({ ...common, loader: async () => response })
      );

      list.toggleSort('name');
      expect(list.sort()).toEqual([{ key: 'name', direction: 'asc' }]);

      list.toggleSort('name');
      expect(list.sort()).toEqual([{ key: 'name', direction: 'desc' }]);

      list.toggleSort('name');
      expect(list.sort()).toEqual([]);
    });

    it('keeps the other columns, in order', () => {
      const list = TestBed.runInInjectionContext(() =>
        paginated({ ...common, loader: async () => response })
      );

      list.toggleSort('a');
      list.toggleSort('b');
      list.toggleSort('a');

      expect(list.sort()).toEqual([
        { key: 'a', direction: 'desc' },
        { key: 'b', direction: 'asc' },
      ]);
    });
  });
});
