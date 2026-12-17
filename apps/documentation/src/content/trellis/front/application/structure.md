---
name: Structure
order: 2
---

# Structure

The application is a set of modules around two libraries: the platform, which talks to the back, and
the shell, which surrounds every page. The application itself only puts them together.

## The workspace

```text
apps/mywiki/                 Composition root: no business page here
├── public/
│   ├── assets/config.json   The configuration, read when the application starts
│   └── i18n/                The texts of the application itself
└── src/
    ├── main.ts              Loads the configuration, then starts Angular
    ├── app/app.config.ts    The platform, the shell and the list of the modules
    ├── app/app.routes.ts    The pages around the modules
    ├── app/home.page.ts     First page after the sign-in
    └── styles/styles.css    Tailwind and the styles of the components
docker/mywiki/               The image of the application
libs/
├── platform/                Configuration, session, permissions, errors, pagination, toasts
├── shell/                   Layout, navigation, breadcrumb, search, error pages
└── modules/                 users, roles, notifications, then yours
    └── blogs/
        ├── model/           What the other modules may see: types, permissions, error codes
        ├── data-access/     The calls to the API
        └── feature/         The descriptor, the pages, the translations
```

| Part            | Change it to                                              | Page                                                      |
| --------------- | --------------------------------------------------------- | --------------------------------------------------------- |
| `apps/mywiki`   | add a module, a page outside the modules, a font          | [Configuration](/trellis/front/application/configuration) |
| `libs/platform` | add a setting or a language, change how an error is shown | [Platform](/trellis/front/application/platform)           |
| `libs/shell`    | change the layout, the navigation or the search           | [Shell](/trellis/front/application/shell)                 |
| `libs/modules`  | add a feature                                             | [Create a module](/trellis/front/module/create)           |

## Who imports what

Each project has a tag, and the imports only go down:

| A project tagged | May import                           |
| ---------------- | ------------------------------------ |
| `app`            | `platform`, `shell`, `module`        |
| `shell`          | `platform`                           |
| `module`         | `platform`, `module`, `module-model` |
| `platform`       | no library of the workspace          |
| `module-model`   | no library of the workspace          |

The shell and the modules never import each other. The shell finds the modules when the application
runs, through [the functions of @mgremy/core](/trellis/front/packages/modules).

ESLint checks the tags. dependency-cruiser adds finer rules, with `pnpm run lint:deps`:

- no circular import;
- a library never imports an application;
- a module only imports the `model` of another module;
- the `data-access` of a module never imports its `feature`;
- only `libs/platform/src/lib/config.ts` reads the environments.

## What happens at the start

1. `main.ts` loads `assets/config.json` and checks it. If it is wrong, the page only shows "The
   application could not be started".
2. Angular starts with `app.config.ts`. The application asks the Gateway who is signed in, with
   `GET /bff/user`.
3. For a signed-in user, it loads the permissions (`GET /api/roles/me/permissions`) and the ids of
   the active modules (`GET /api/modules`).
4. The router opens the page. Without a session, `authenticatedGuard` sends the browser to the
   sign-in page, then back to the page it asked for.
5. The code of a module is only downloaded when one of its pages opens.

## The routes

> apps/mywiki/src/app/app.routes.ts

```typescript
export const appRoutes: Routes = [
  // Public: the Gateway comes here when it refuses a login
  { path: 'account-unavailable', component: AccountUnavailablePage },
  {
    path: '',
    canMatch: [authenticatedGuard],
    component: ShellLayout,
    data: { breadcrumb: 'shell.home' },
    children: [
      { path: '', pathMatch: 'full', component: HomePage },
      { path: 'forbidden', component: ForbiddenPage },
      moduleRoutes(),
      { path: '**', component: NotFoundPage },
    ],
  },
];
```

`moduleRoutes()` mounts each module under its id: the pages of `blogs` are under `/blogs`. Add a
page that belongs to no module next to `HomePage`, before `moduleRoutes()`. A page that needs no
sign-in goes next to `account-unavailable`, outside the layout.

## The native modules

`users`, `roles` and `notifications` are ordinary modules, written in your workspace: change their
pages as you like. To remove one:

1. Take its descriptor (`ROLES_MODULE`) out of `app.config.ts`.
2. Delete its folder in `libs/modules`, and its paths in `tsconfig.base.json`.

`roles` adds a tab to the page of a user, so it requires `users`: without `users`, remove `roles`
too.
