---
name: Pagination
order: 5
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/src/lib/pagination'
---

# Pagination

**paginated()** creates a list loading its pages from a state of page, size, sort and filters. The
library imposes no format: the application maps the state to the parameters of its API with
**toParams**, and a response to a page with **toPage**. It must run in an injection context.

```typescript
protected readonly users = paginated({
  stream: ({ params }) => this._api.list(params),
  toParams: ({ page, pageSize, sort, filters }) => ({ page, pageSize, sort, filters }),
  toPage: (response) => ({ items: response.items, totalPages: response.totalPages }),
  initial: { pageSize: 10 },
});
```

## Loading

Give exactly one of these:

- **stream**: an Observable, the **HttpClient** case;
- **loader**: a promise, with an **abortSignal** to cancel a request that is no longer needed;
- **resource**: any resource, given the parameters of the list.

The list loads again whenever the state, so the parameters, change.

## State

|    name    |                   type                   |                 description                 |
| :--------: | :--------------------------------------: | :-----------------------------------------: |
|    page    |            **WritableSignal**            |       Current page, starting at **1**       |
|  pageSize  |            **WritableSignal**            |              **20** by default              |
|    sort    | **WritableSignal<{ key, direction }[]>** |      Sorted columns, in priority order      |
|  filters   |            **WritableSignal**            | The type is yours, **undefined** by default |
|   items    |                **Signal**                |   Items of the page, empty while nothing    |
| totalPages |                **Signal**                |             **0** while nothing             |
| isLoading  |                **Signal**                |                                             |
|   error    |                **Signal**                |           Reading it never throws           |

- **toggleSort(key)** cycles the sort of a column: none, ascending, descending, none.
- **reload()** loads the current page again.
- **initial** gives a starting state, partial.
