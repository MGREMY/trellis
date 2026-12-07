---
name: Utils
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/utils'
---

# Utils

**@mgremy/core/utils** bundles types and functions usable in several places. It depends on nothing
else of the library.

## MaybeAsync and toPromise

**MaybeAsync<T>** is a value, a promise of it or an Observable of it. It is the type the options of
the factories accept, so that a function can return what suits it: **toPromise** converts it to a
promise, using the first value of an Observable.

### Usage

```typescript
const permissions: MaybeAsync<string[]> = this.http.get<string[]>('/api/permissions');

const list: string[] = await toPromise(permissions);
```

## hasProperty

**hasProperty** is a function that returns if an unknown object has or not a given key.

### Implementation

```typescript
export function hasProperty<K extends PropertyKey>(
  value: unknown,
  key: K
): value is Record<K, unknown> {
  return typeof value === 'object' && value !== null && value !== undefined && key in value;
}
```

## toURLSearchParams

**toURLSearchParams** is a helper giving a generic way to append query parameters to HTTP requests.
You can create handlers and use them in order to add more functionalities.

### Implementation

```typescript
type ToURLSearchParamsHandler = (params: URLSearchParams) => void;

export function toURLSearchParams(...handlers: ToURLSearchParamsHandler[]): URLSearchParams {
  const urlSearchParams = new URLSearchParams();

  handlers.forEach((handler) => handler(urlSearchParams));

  return urlSearchParams;
}
```

### Usage

```typescript
const withSearch =
  (search: string) =>
  (params: URLSearchParams): void =>
    params.set('search', search);

const queryUrl: string = `${API_URI}/users?${toURLSearchParams(withSearch('john'))}`;
```

> Paginated lists are sent in the body of a **QUERY** request, not in the query string:
>
> ```typescript
> this.http.request('QUERY', `${API_URI}/users`, { body: paginationRequest });
> ```

## zParse

**zParse** is a [RxJS](https://rxjs.dev) helper giving a way to parse an element using
[Zod](https://zod.dev) in a simple .pipe() handler on an observable.

### Implementation

```typescript
import { map, pipe } from 'rxjs';
import * as z from 'zod';

export function zParse<T extends z.ZodType>(zObj: T) {
  return pipe(map((data: unknown): z.infer<T> => zObj.parse(data)));
}
```

### Usage

```typescript
const user: User = this.http.get(queryUrl).pipe(zParse(ZUser));
```
