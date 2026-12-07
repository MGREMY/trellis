import {
  computed,
  resource,
  ResourceLoaderParams,
  ResourceRef,
  Signal,
  signal,
  WritableSignal,
} from '@angular/core';
import { rxResource, RxResourceOptions } from '@angular/core/rxjs-interop';

/** Direction of a sort. */
export type SortDirection = 'asc' | 'desc';

/** One sorted column. */
export interface PaginatedSort {
  readonly key: string;
  readonly direction: SortDirection;
}

/** Current state of a `paginated` list, given to `toParams`. */
export interface PaginatedState<TFilters = undefined> {
  /** Current page, starting at 1 */
  readonly page: number;
  readonly pageSize: number;
  /** Sorted columns, in priority order */
  readonly sort: readonly PaginatedSort[];
  readonly filters: TFilters;
}

/** What `toPage` extracts from a response. */
export interface PaginatedPage<TItem> {
  readonly items: readonly TItem[];
  readonly totalPages: number;
}

interface PaginatedBase<TParams, TResponse, TItem, TFilters> {
  /** Builds the request parameters from the state; the list reloads whenever they change. */
  toParams: (state: PaginatedState<TFilters>) => TParams;
  /** Extracts the items and the number of pages from a response. */
  toPage: (response: TResponse) => PaginatedPage<TItem>;
  /** Starting state, page 1 and 20 items per page by default. */
  initial?: Partial<PaginatedState<TFilters>>;
}

/** Options of `paginated`: exactly one of `stream`, `loader` or `resource` loads the data. */
export type PaginatedOptions<TParams, TResponse, TItem, TFilters = undefined> = PaginatedBase<
  TParams,
  TResponse,
  TItem,
  TFilters
> &
  (
    | {
        /** Loads a page with an Observable (the `HttpClient` data-access case). */
        stream: NonNullable<RxResourceOptions<TResponse, TParams>['stream']>;
        loader?: never;
        resource?: never;
      }
    | {
        /** Loads a page with a promise; `abortSignal` aborts a request that is no longer needed. */
        loader: (params: ResourceLoaderParams<TParams>) => Promise<TResponse>;
        stream?: never;
        resource?: never;
      }
    | {
        /** Uses any resource, given the parameters of the list. */
        resource: (params: () => TParams) => ResourceRef<TResponse | undefined>;
        stream?: never;
        loader?: never;
      }
  );

/** A paginated, sortable, filterable list, see `paginated`. */
export interface Paginated<TItem, TFilters = undefined> {
  readonly page: WritableSignal<number>;
  readonly pageSize: WritableSignal<number>;
  readonly sort: WritableSignal<readonly PaginatedSort[]>;
  readonly filters: WritableSignal<TFilters>;
  /** Items of the current page, empty while nothing is loaded or when loading failed. */
  readonly items: Signal<readonly TItem[]>;
  /** Number of pages, 0 while nothing is loaded or when loading failed. */
  readonly totalPages: Signal<number>;
  readonly isLoading: Signal<boolean>;
  /** The loading error, `undefined` when there is none. Reading it never throws. */
  readonly error: Signal<unknown>;
  /** Cycles the sort of a column: none, ascending, descending, none. */
  toggleSort(key: string): void;
  /** Loads the current page again. */
  reload(): void;
}

/**
 * Creates a list loading its pages from a state of page, size, sort and filters. The format of the requests and of
 * the responses is the business of the application: it gives `toParams` and `toPage`. Must run in an injection
 * context.
 *
 * @param options - How to load, how to map the state and the response, and the starting state
 *
 * @example
  const users = paginated({
    stream: ({ params }) => usersApi.list(params),
    toParams: ({ page, pageSize }) => ({ page, pageSize }),
    toPage: (response) => ({ items: response.data, totalPages: response.totalPages }),
  });
  users.page.set(2);
  users.toggleSort('createdAt');
 */
export function paginated<TParams, TResponse, TItem, TFilters = undefined>(
  options: PaginatedOptions<TParams, TResponse, TItem, TFilters>
): Paginated<TItem, TFilters> {
  const page = signal(options.initial?.page ?? 1);
  const pageSize = signal(options.initial?.pageSize ?? 20);
  const sort = signal<readonly PaginatedSort[]>(options.initial?.sort ?? []);
  const filters = signal(options.initial?.filters as TFilters);

  const params = computed(() =>
    options.toParams({
      page: page(),
      pageSize: pageSize(),
      sort: sort(),
      filters: filters(),
    })
  );

  const source = createResource(options, params);
  // hasValue() is false in the error state, where value() would throw
  const current = computed(() =>
    source.hasValue() ? options.toPage(source.value() as TResponse) : undefined
  );

  return {
    page,
    pageSize,
    sort,
    filters,
    items: computed(() => current()?.items ?? []),
    totalPages: computed(() => current()?.totalPages ?? 0),
    isLoading: source.isLoading,
    error: source.error,
    toggleSort: (key) =>
      sort.update((sorts) => {
        const index = sorts.findIndex((entry) => entry.key === key);
        if (index === -1) return [...sorts, { key, direction: 'asc' }];
        if (sorts[index].direction === 'asc') {
          return sorts.map((entry, i) => (i === index ? { key, direction: 'desc' } : entry));
        }
        return sorts.filter((_, i) => i !== index);
      }),
    reload: () => void source.reload(),
  };
}

function createResource<TParams, TResponse, TItem, TFilters>(
  options: PaginatedOptions<TParams, TResponse, TItem, TFilters>,
  params: () => TParams
): ResourceRef<TResponse | undefined> {
  if (options.resource) return options.resource(params);
  if (options.loader) return resource({ params, loader: options.loader });

  return rxResource({ params, stream: options.stream as never }) as ResourceRef<
    TResponse | undefined
  >;
}
