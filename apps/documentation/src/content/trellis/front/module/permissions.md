---
name: Permissions
order: 5
---

# Permissions

The front hides what the user cannot do. It is only a comfort: the API
[checks each request](/trellis/back/module/permissions).

## Declare them

The generated module has `Read` and `Write`. Add the third one of the back:

> libs/modules/blogs/model/src/blogs.permissions.ts

```typescript
/** Permissions of the module, the same as on the back */
export const BlogsPermissions = {
  Read: 'blogs:read',
  Write: 'blogs:write',
  Delete: 'blogs:delete',
} as const;
```

The permissions of the user are loaded when the application starts. There is nothing to load here.

## The whole module

The `requirement` of the descriptor protects everything at once:

> libs/modules/blogs/feature/src/module.ts

```typescript
requirement: { permissions: BlogsPermissions.Read },
```

Without `blogs:read`, the module is not in the navigation, its search and its notifications give
nothing, and every page under `/blogs` is the forbidden page.

## A route

A page that needs more has its own guard:

> libs/modules/blogs/feature/src/blogs.routes.ts

```typescript
import { BlogsPermissions } from '@libs/blogs/model';
import { authorizedGuard } from '@libs/platform';
```

```typescript
{
  path: 'new',
  canMatch: [authorizedGuard({ permissions: BlogsPermissions.Write })],
  loadComponent: () => import('./pages/blog-form/blog-form.page'),
},
```

Add the same `canMatch` to `edit`. A user without `blogs:write` gets the forbidden page, and the
code of the page is not downloaded.

## A button

`injectAuthorization()` answers in the page. In the list, only the users who can write see the
button that creates a blog:

> libs/modules/blogs/feature/src/pages/blog-list/blog-list.page.ts

```typescript
import { BlogsPermissions } from '@libs/blogs/model';
import { apiPaginated, injectAuthorization, Pager, SortHeader } from '@libs/platform';
```

```typescript
private readonly _authorization = injectAuthorization();

protected readonly canWrite = computed(() =>
  this._authorization.isAuthorized({ permissions: BlogsPermissions.Write })
);
```

> libs/modules/blogs/feature/src/pages/blog-list/blog-list.page.html

```angular-html
@if (canWrite()) {
  <a
    mgButton
    variant="primary"
    routerLink="new">
    {{ 'blogs.list.new' | translate }}
  </a>
}
```

The detail has two buttons, and two permissions:

> libs/modules/blogs/feature/src/pages/blog-detail/blog-detail.page.ts

```typescript
protected readonly canWrite = computed(() =>
  this._authorization.isAuthorized({ permissions: BlogsPermissions.Write })
);
protected readonly canDelete = computed(() =>
  this._authorization.isAuthorized({ permissions: BlogsPermissions.Delete })
);
```

> libs/modules/blogs/feature/src/pages/blog-detail/blog-detail.page.html

```angular-html
@if (canWrite()) {
  <a
    mgButton
    routerLink="edit">
    {{ 'blogs.detail.edit' | translate }}
  </a>
}
@if (canDelete()) {
  <button
    mgButton
    variant="danger"
    type="button"
    [mgDialogTrigger]="confirmDelete">
    {{ 'blogs.detail.delete' | translate }}
  </button>
}
```

## The navigation

An entry of the [navigation](/trellis/front/module/navigation) follows the `requirement` of its
module. Give it one of its own only when it needs more:

```typescript
{
  label: 'blogs.nav.new',
  path: 'blogs/new',
  requirement: { permissions: BlogsPermissions.Write },
}
```

## More than one permission

| Requirement                                                         | The user needs |
| ------------------------------------------------------------------- | -------------- |
| `{ permissions: ['blogs:write', 'blogs:delete'] }`                  | both           |
| `[{ permissions: 'blogs:write' }, { permissions: 'blogs:delete' }]` | one of them    |

The other forms are in [authorization](/trellis/front/packages/authorization).
