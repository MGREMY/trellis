---
name: Utils
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/utils'
---

# Utils

**@mgremy/core/utils** bundles types and functions usable in several places. It depends on nothing
else of the library.

## MaybeAsync and toPromise

`MaybeAsync<T>` is a value, a promise of it or an Observable of it. It is the type the options of
the factories accept, so that a function can return what suits it: **toPromise** converts it to a
promise, using the first value of an Observable (**undefined** when it completes without one).

### Usage

```typescript
const permissions: MaybeAsync<string[]> = this.http.get<string[]>('/api/permissions');

const list: string[] = await toPromise(permissions);
```

## hasProperty

**hasProperty** tells whether an unknown value is an object holding a given key, and narrows its
type.

### Implementation

```typescript
export function hasProperty<K extends PropertyKey>(
  value: unknown,
  key: K
): value is Record<K, unknown> {
  return typeof value === 'object' && value !== null && key in value;
}
```

## zParse

**zParse** is a [RxJS](https://rxjs.dev) helper giving a way to parse an element using
[Zod](https://zod.dev) in a simple .pipe() handler on an observable. A value that does not match
errors the stream with a **ZodError**.

### Implementation

```typescript
import { map, pipe } from 'rxjs';
import * as z from 'zod';

export function zParse<T extends z.ZodType>(schema: T) {
  return pipe(map((data: unknown): z.infer<T> => schema.parse(data)));
}
```

### Usage

```typescript
const user: Observable<User> = this.http.get('/api/users/me').pipe(zParse(UserSchema));
```
