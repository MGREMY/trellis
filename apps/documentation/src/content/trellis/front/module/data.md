---
name: Model and API
order: 2
---

# Model and API

The `model` library describes what the API returns, the `data-access` library calls it. This page
follows the [endpoints](/trellis/back/module/endpoints) of the back.

## The model

A [Zod](https://zod.dev) schema describes a response, and the type is inferred from it.

> libs/modules/blogs/model/src/blog.model.ts

```typescript
import { isoDate } from '@mgremy/core/models';

import * as z from 'zod';

/** Schema of a blog returned by the API */
export const BlogSchema = z.object({
  id: z.guid(),
  title: z.string(),
  content: z.string(),
  createdAt: isoDate,
  /** Sent back with a change: the API refuses it when the blog changed since */
  version: z.number(),
});

/** A blog */
export type Blog = z.output<typeof BlogSchema>;

/** What the user writes in a blog */
export type BlogDraft = Pick<Blog, 'title' | 'content'>;

/** Longest title accepted by the API */
export const BLOG_TITLE_MAX_LENGTH = 200;
```

> libs/modules/blogs/model/src/index.ts

```typescript
export * from './blog.model';
export * from './blogs.permissions';
```

- The names are the ones of `BlogApiResponse`, in camelCase.
- `BlogDraft` is the body of a creation, the `BlogCreateApiRequest` of the back.
- `BLOG_TITLE_MAX_LENGTH` copies the rule of the back, for the form of the next page.

## Dates

The API sends the dates as texts. `isoDate` turns them into `Date`: `blog.createdAt` is ready for a
page. To send one, turn it back into a text:

```typescript
z.encode(isoDate, new Date());
```

A date that can be missing is `isoDate.nullable()`.

## The calls

> libs/modules/blogs/data-access/src/blogs.api.ts

```typescript
import { ApiErrorHandler, onApiError } from '@mgremy/core';
import { zParse } from '@mgremy/core/utils';

import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Blog, BlogDraft, BlogSchema } from '@libs/blogs/model';
import {
  ApiError,
  injectConfig,
  PaginationRequest,
  PaginationResponse,
  PaginationResponseSchema,
  SearchItem,
  SearchItemSchema,
} from '@libs/platform';
import { Observable } from 'rxjs';
import * as z from 'zod';

/** Endpoints of the module. Each call receives the function handling its errors */
@Injectable()
export class BlogsApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = `${injectConfig().apiUrl}/blogs`;

  /** One page of the blogs */
  get(
    request: PaginationRequest,
    onError?: ApiErrorHandler<ApiError>
  ): Observable<PaginationResponse<Blog>> {
    return this._http
      .request('QUERY', this._url, { body: request, context: onApiError(onError) })
      .pipe(zParse(PaginationResponseSchema(BlogSchema)));
  }

  /** Blogs matching a text, chosen by the back */
  search(
    query: string,
    take: number,
    onError?: ApiErrorHandler<ApiError>
  ): Observable<SearchItem[]> {
    return this._http
      .get(`${this._url}/search`, { params: { q: query, take }, context: onApiError(onError) })
      .pipe(zParse(z.array(SearchItemSchema)));
  }

  /** One blog */
  getById(id: string, onError?: ApiErrorHandler<ApiError>): Observable<Blog> {
    return this._http
      .get(`${this._url}/${id}`, { context: onApiError(onError) })
      .pipe(zParse(BlogSchema));
  }

  /** Creates a blog */
  create(draft: BlogDraft, onError?: ApiErrorHandler<ApiError>): Observable<Blog> {
    return this._http
      .post(this._url, draft, { context: onApiError(onError) })
      .pipe(zParse(BlogSchema));
  }

  /** Changes a blog, refused when it changed since `version` */
  update(
    id: string,
    draft: BlogDraft,
    version: number,
    onError?: ApiErrorHandler<ApiError>
  ): Observable<Blog> {
    return this._http
      .put(`${this._url}/${id}`, { ...draft, version }, { context: onApiError(onError) })
      .pipe(zParse(BlogSchema));
  }

  /** Deletes a blog */
  delete(id: string, onError?: ApiErrorHandler<ApiError>): Observable<unknown> {
    return this._http.delete(`${this._url}/${id}`, { context: onApiError(onError) });
  }
}
```

> libs/modules/blogs/data-access/src/index.ts

```typescript
export * from './blogs.api';
```

- `injectConfig().apiUrl` is the address of the API, from the
  [configuration](/trellis/front/packages/config).
- `zParse` checks the response: one that does not match the schema is an error, not a wrong page.
- `onError` is given by the page that calls, see [errors](/trellis/front/module/errors).

## Provide the service

`BlogsApi` is `@Injectable()`, without `providedIn: 'root'`. It belongs to the module, which
provides it in a file of its own:

> libs/modules/blogs/feature/src/blogs.providers.ts

```typescript
import { Provider } from '@angular/core';
import { BlogsApi } from '@libs/blogs/data-access';

/** Services shared by the pages, the search and the notifications of the module */
const blogsProviders: Provider[] = [BlogsApi];

export default blogsProviders;
```

Load this file from the descriptor:

> libs/modules/blogs/feature/src/module.ts

```typescript
import { AppModule } from '@mgremy/core/modules';

import { BlogsPermissions } from '@libs/blogs/model';
import type { AppRequirement } from '@libs/platform';

/** Descriptor of the module, in the main bundle: everything else goes through an `import()` */
export const BLOGS_MODULE: AppModule<AppRequirement> = {
  id: 'blogs',
  requirement: { permissions: BlogsPermissions.Read },
  providers: () => import('./blogs.providers'),
  routes: () => import('./blogs.routes'),
  translations: {
    'en-US': () => import('./i18n/en-US.json'),
    'fr-FR': () => import('./i18n/fr-FR.json'),
  },
};
```

The pages can now `inject(BlogsApi)`. The service is created the first time it is used, and the
rules of this list are in [modules](/trellis/front/packages/modules).

## A paginated list

The list of the back is a `QUERY` with a page, sorts and filters in its body. Do not write this
request by hand: `apiPaginated`, from `@libs/platform`, holds it and loads the page again each time
it changes.

```typescript
protected readonly blogs = apiPaginated((request) => this._blogsApi.get(request));
```

| Member                | Does                                                             |
| --------------------- | ---------------------------------------------------------------- |
| `items()`             | The items of the page, empty while it loads or when it failed    |
| `isLoading()`         | Whether a page is loading                                        |
| `error()`             | The error of the loading, `undefined` without one                |
| `totalPages()`        | The number of pages                                              |
| `page`, `pageSize`    | The current page, from 1, and its size, 15 by default            |
| `sort`, `filters`     | The sorts and the filters of the request                         |
| `toggleSort('title')` | Changes the sort of a property: ascending, descending, then none |
| `reload()`            | Loads the same page again                                        |

`page`, `pageSize`, `sort` and `filters` are signals that you can set. This one keeps the blogs
whose title contains a text:

```typescript
protected filterByTitle(title: string): void {
  this.blogs.filters.set([
    {
      propertyName: 'title',
      filterOperator: FilterRequestOperator.Contains,
      value: title,
      filterLogic: FilterRequestLogic.And,
    },
  ]);
}
```

The list goes back to the first page when its filters change.

For a filter that the list always has, use the option `where`. The first page also comes back when
its result changes:

```typescript
protected readonly roles = apiPaginated((request) => this._rolesApi.get(request), {
  where: () => [
    {
      propertyName: 'users.userId',
      filterOperator: FilterRequestOperator.Equal,
      value: this.userId(),
      filterLogic: FilterRequestLogic.And,
    },
  ],
});
```

The operators are explained with the [endpoints](/trellis/back/module/endpoints) of the back.

## Change a blog with its version

`version` comes with the blog, and goes back with the change:

```http
PUT /api/blogs/0199b1a4-0000-7000-8000-000000000000

{ "title": "My blog", "content": "Hello", "version": 7 }
```

When someone else changed the blog since, the API refuses with the code `concurrency_conflict`, and
the user reads “Someone else has changed it: reload, then try again”. There is nothing to write for
this, as long as you send the version that was loaded with the blog, never a newer one.
