---
name: Platform
order: 4
---

# Platform

`libs/platform` connects the application to its back. It sets up the services of
[@mgremy/core](/trellis/front/packages) for this application, and adds what depends on the format of
the API: the errors and the pages of a list.

Everything is imported from `@libs/platform`. `providePlatform()`, in `app.config.ts`, provides it
all.

## Session

> libs/platform/src/lib/auth.ts

```typescript
export const auth = createAuth();
export const { provideAuth, injectAuth, authenticatedGuard, anonymousGuard } = auth;
```

`injectAuth()` gives the session: `isAuthenticated()`, `login()`, `logout()`. It is only the session
of the Gateway. The name and the email of the user come from `GET /api/users/me`, in the `users`
module.

Two things happen without any code:

- a request that changes something carries the anti-forgery header the Gateway expects;
- a `401` sends the user to the sign-in page. A refused anti-forgery token is renewed, and the
  request is sent once more.

The options are in [auth](/trellis/front/packages/auth).

## Permissions

`authorization`, in the same file, loads the permissions from `GET /api/roles/me/permissions`.

- `authorizedGuard(...)` protects a route;
- `injectAuthorization()` hides a button;
- `AppRequirement` is the type of what a module, a route or an entry of the navigation may require.

See [permissions](/trellis/front/module/permissions) for examples in a module, and
[authorization](/trellis/front/packages/authorization) to add a kind of requirement of your own.

## Errors

The API answers an error with a stable code, never with a text. `ApiProblem` is its type: `code`,
`params`, and `errors` for the invalid values of a form.

A module [handles its own errors](/trellis/front/module/errors). What it does not handle ends in a
toast, whose text is found by `to-message.ts`, in this order:

1. the code, when it is one of the platform (`validation_failed`, `concurrency_conflict`...);
2. the status: `403`, `404`, `409`, or no answer at all;
3. "The server has failed" from `500` up, "Unknown error" for the rest.

The texts are under `errors`, in `libs/platform/src/i18n`. To do something else than a toast, change
`notify` in `error-handling.ts`. It never changes the page, and shows nothing for a `401`, since the
user is leaving for the sign-in page.

## Toasts

```typescript
private readonly _toast = inject(AppToast);

this._toast.success({ text: 'blogs.form.saved', params: { title } });
```

| Method      | For                          |
| ----------- | ---------------------------- |
| `success()` | an action that worked        |
| `error()`   | something that failed        |
| `info()`    | news, such as a notification |

A message has the key of its text, its `params`, and a `link` that opens a page. A toast stays 5
seconds at the bottom of the page: its place and its duration are in `app-toast.ts`.

## Lists

`apiPaginated()` loads a list of the API one page at a time, and loads it again when the page, the
sort or the filters change:

```typescript
protected readonly blogs = apiPaginated((request) => this._api.get(request, this._onError));
```

| Member                           | What it is                                               |
| -------------------------------- | -------------------------------------------------------- |
| `items`                          | The current page, empty while it loads or when it failed |
| `page`, `pageSize`, `totalPages` | Where the list is. 15 items by page, as on the back      |
| `sort`, `toggleSort()`           | The sorted columns: none, ascending, descending          |
| `filters`                        | The filters. Changing them goes back to the first page   |
| `isLoading`, `error`, `reload()` | The state of the request                                 |

The `where` option adds filters that are always sent, such as the user whose roles are listed.

Two components go with it: `app-pager` shows the pages, and `appSortHeader` makes a column sortable.

```html
<th
  appSortHeader="title"
  [list]="blogs">
  {{ 'blogs.fields.title' | translate }}
</th>

<app-pager [list]="blogs" />
```

`app` is the [prefix](/trellis/front/application/create) given to the generator. A whole page is
written in [pages](/trellis/front/module/pages), and the operators of the filters are in
`pagination.model.ts`.

## Translations

> libs/platform/src/lib/translation.ts

The texts come from four places, merged in this order: the platform, the shell, the active modules
and the application (`apps/mywiki/public/i18n`). With the same key twice, the last one wins: the
application can replace any text without touching a library.

To add a language, such as `de-DE`:

1. Add it to `languages`, with its Angular locale (`@angular/common/locales/de`), and to
   `PLATFORM_TRANSLATIONS`.
2. Add `de-DE.json` in `libs/platform/src/i18n` and in `apps/mywiki/public/i18n`.
3. Do the same in the shell: `libs/shell/src/i18n`, and the list of `shell-translations.ts`.
4. In each module, add the file in `feature/src/i18n`, and its line under `translations` in
   `module.ts`.

The language then appears in the menu of the top bar. Each library has a test that fails when its
languages do not have the same keys.
