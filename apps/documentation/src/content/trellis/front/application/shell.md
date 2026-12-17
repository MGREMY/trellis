---
name: Shell
order: 5
---

# Shell

`libs/shell` is what surrounds every page. It knows no module: it shows what the active ones
declare, filtered by what the user may see.

## The layout

`ShellLayout` is the component of the main route. Its template is
`libs/shell/src/lib/layout/shell-layout/shell-layout.html`.

| Place   | Shows                                                                                     |
| ------- | ----------------------------------------------------------------------------------------- |
| Top bar | The title, the search, what the modules add, the language, the theme, the sign-out button |
| Left    | The navigation                                                                            |
| Main    | The breadcrumb, then the page                                                             |

On a small screen, the navigation goes above the page. The title is the key `app.title`, in
`apps/mywiki/public/i18n`.

## The navigation

Each module declares its entries in its descriptor, with a `section` and an `order`
([see how](/trellis/front/module/navigation)). The shell groups them in three sections:

> libs/shell/src/lib/nav/nav-sections.ts

```typescript
const SECTIONS = ['content', 'admin', 'other'] as const;
```

An entry without a section, or with one that is not in the list, goes to `other`. An empty section
is not shown. To add a section:

1. Add its id to `SECTIONS`, where it must appear.
2. Add its title under `shell.nav.sections`, in each file of `libs/shell/src/i18n`.

## The breadcrumb

It follows the `data.breadcrumb` of the routes, from the home page to the current one. It is hidden
on the home page. [A module](/trellis/front/module/navigation) gives a text or, for the name of a
blog, a resolver.

## The search

The search of the top bar opens a dialog and asks every module that can be searched. Each one has
its own group of results: a module that fails, or takes more than 3 seconds, does not hold the
others back.

On a page of a module that can be searched, the user chooses between everywhere and this module. The
first choice is everywhere. To start with the module:

> apps/mywiki/src/app/app.config.ts

```typescript
provideShell({ searchScope: 'module' }),
```

## Add something to the top bar

The top bar is a slot, `SHELL_TOOLBAR`. A module adds a component to it, from its descriptor. The
native modules use it for the bell of the notifications and the name of the user.

> libs/modules/blogs/feature/src/module.ts

```typescript
import { AppModule, contribute } from '@mgremy/core/modules';

import { AppRequirement, SHELL_TOOLBAR } from '@libs/platform';
```

```typescript
slots: [
  contribute(SHELL_TOOLBAR, {
    label: 'blogs.toolbar.title',
    order: 50,
    component: () => import('./blogs-shortcut/blogs-shortcut'),
  }),
],
```

`blogs-shortcut.ts` has the component as its default export. When the module is not active, the
component is not there, and its code is not downloaded.

## The error pages

| Page                     | When                                                        | Address                |
| ------------------------ | ----------------------------------------------------------- | ---------------------- |
| `NotFoundPage`           | The address does not exist, or its module is not active     | the one asked for      |
| `ForbiddenPage`          | The user lacks the permission                               | the one asked for      |
| `AccountUnavailablePage` | The sign-in worked, but the application refuses the account | `/account-unavailable` |

The first two are inside the layout. They keep the address of the page: once the user has the
permission, reloading is enough.

The last one is public, without the layout: the user has no session. The Gateway sends the browser
there when the account was deleted, or when the API did not answer during the sign-in.

Their texts are in `libs/shell/src/i18n`, their components in `libs/shell/src/lib/pages`.

## The home page

`apps/mywiki/src/app/home.page.ts` only shows the title. It is yours to write. It belongs to the
application, so it may import the `feature` of any module.
