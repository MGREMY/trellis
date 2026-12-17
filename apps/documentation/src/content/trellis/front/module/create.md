---
name: Create a module
order: 1
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/plugin'
---

# Create a module

A module has the same id on the back and on the front. The generator creates an empty one; the next
pages fill it, with the example of the [back](/trellis/back/module/create): a module `blogs` in an
application `mywiki`.

## Generate it

Create the module of the back first, then this one. From the root of the workspace:

```bash
pnpm exec nx g @mgremy/plugin:module blogs --app mywiki
```

The id is the one of the back: plural, in kebab-case. `Blogs` on the back is `blogs` here,
`BlogPosts` is `blog-posts`.

## Options

| Option       | Type      | Default | Description                               |
| ------------ | --------- | ------- | ----------------------------------------- |
| `name`       | `string`  |         | Id of the module, the same as on the back |
| `app`        | `string`  |         | Application declaring the module          |
| `skipFormat` | `boolean` | `false` | Skips the formatting of the files         |

## What you get

Three libraries. Without their configuration files:

```text
libs/modules/blogs/
├── model/src/
│   ├── index.ts
│   └── blogs.permissions.ts      blogs:read and blogs:write
├── data-access/src/
│   └── index.ts                  Empty: the calls to the API go here
└── feature/src/
    ├── index.ts
    ├── module.ts                 The descriptor, BLOGS_MODULE
    ├── blogs.routes.ts           No route yet
    └── i18n/
        ├── en-US.json            Empty
        ├── fr-FR.json            Empty
        └── translations.spec.ts  Checks that the languages have the same keys
```

| Library       | Import                    | Holds                                       | Used by          |
| ------------- | ------------------------- | ------------------------------------------- | ---------------- |
| `model`       | `@libs/blogs/model`       | Types, permissions, error codes             | every module     |
| `data-access` | `@libs/blogs/data-access` | The calls to the API                        | this module only |
| `feature`     | `@libs/blogs/feature`     | The descriptor, the pages, the translations | the application  |

`pnpm run lint:deps` fails when a module imports anything but the `model` of another one.

The module has no page and no call to the API: they are yours to write. The native modules `users`,
`roles` and `notifications`, in `libs/modules`, are complete examples.

## The descriptor

It tells the application what the module is made of.

> libs/modules/blogs/feature/src/module.ts

```typescript
import { AppModule } from '@mgremy/core/modules';

import { BlogsPermissions } from '@libs/blogs/model';
import type { AppRequirement } from '@libs/platform';

/** Descriptor of the module, in the main bundle: everything else goes through an `import()` */
export const BLOGS_MODULE: AppModule<AppRequirement> = {
  id: 'blogs',
  requirement: { permissions: BlogsPermissions.Read },
  routes: () => import('./blogs.routes'),
  translations: {
    'en-US': () => import('./i18n/en-US.json'),
    'fr-FR': () => import('./i18n/fr-FR.json'),
  },
};
```

It is loaded with the application, whether the module is active or not. Everything heavier than a
text goes through an `import()`, so that it is only downloaded when it is needed. All its properties
are in [modules](/trellis/front/packages/modules).

## How it is registered

The generator adds the descriptor to the application:

> apps/mywiki/src/app/app.config.ts

```typescript
import { BLOGS_MODULE } from '@libs/blogs/feature';
```

```typescript
provideAppModules({
  modules: [USERS_MODULE, ROLES_MODULE, NOTIFICATIONS_MODULE, BLOGS_MODULE],
}),
```

When this list is written another way, the generator does not change it, and prints what to add.

The routes need nothing more: `moduleRoutes()`, in `app.routes.ts`, mounts every module under its
id. The ones of this module are under `/blogs`.

## Activate it

There is no setting on the front: the back decides. Once the user is signed in, the application asks
for `GET /api/modules`, the ids of the active modules.

| Module                                | Result                                             |
| ------------------------------------- | -------------------------------------------------- |
| active on the back, declared here     | It works                                           |
| not active on the back                | No entry in the navigation, `/blogs` is a 404 page |
| active on the back, not declared here | A warning in the console, nothing else             |

To activate it, see the [back](/trellis/back/module/create). The user also needs `blogs:read`, the
`requirement` of the descriptor: without it, `/blogs` shows the forbidden page.

## Check it

```bash
pnpm exec nx build mywiki
```

## Next

1. [Model and API](/trellis/front/module/data)
2. [Pages](/trellis/front/module/pages)
3. [Errors](/trellis/front/module/errors)
4. [Permissions](/trellis/front/module/permissions)
5. [Navigation and search](/trellis/front/module/navigation)
6. [Translations](/trellis/front/module/translations)
7. [Notifications](/trellis/front/module/notifications)
