---
name: Navigation and search
order: 6
---

# Navigation and search

The layout around the pages belongs to the shell (`libs/shell`). A module only tells it what to
show: its entries, the names of its pages, its search results.

## An entry in the menu

> libs/modules/blogs/feature/src/module.ts

```typescript
import { AppModule } from '@mgremy/core/modules';

import { heroDocumentText } from '@ng-icons/heroicons/outline';

import { BlogsPermissions } from '@libs/blogs/model';
import type { AppRequirement } from '@libs/platform';

/** Descriptor of the module, in the main bundle: everything else goes through an `import()` */
export const BLOGS_MODULE: AppModule<AppRequirement> = {
  id: 'blogs',
  requirement: { permissions: BlogsPermissions.Read },
  providers: () => import('./blogs.providers'),
  routes: () => import('./blogs.routes'),
  nav: [
    {
      label: 'blogs.nav.title',
      path: 'blogs',
      icon: heroDocumentText,
      section: 'content',
      order: 10,
    },
  ],
  translations: {
    'en-US': () => import('./i18n/en-US.json'),
    'fr-FR': () => import('./i18n/fr-FR.json'),
  },
  search: () => import('./blogs.search'),
};
```

This is the descriptor with the search, written at the end of this page.

| Property      | Does                                                                          |
| ------------- | ----------------------------------------------------------------------------- |
| `label`       | Translation key                                                               |
| `path`        | The page, from the root of the application. Without one, the entry is a group |
| `icon`        | An SVG: import the constant of the icon from `@ng-icons/heroicons/outline`    |
| `section`     | `content`, `admin` or `other`. Any other value goes to `other`                |
| `order`       | Position in the menu, the lowest first                                        |
| `requirement` | What the user needs, on top of the one of the module                          |
| `children`    | Entries below this one                                                        |

The sections are the ones of the shell, in `libs/shell/src/lib/nav/nav-sections.ts`.

## The breadcrumb

Each route gives its name in `data.breadcrumb`, and the shell shows the path:
`Home / Blogs / My blog / Edit the blog`.

> libs/modules/blogs/feature/src/blogs.routes.ts

```typescript
import { blogTitleBreadcrumb } from './blog-title.breadcrumb';

import { Routes } from '@angular/router';
import { BlogsPermissions } from '@libs/blogs/model';
import { authorizedGuard } from '@libs/platform';

/** Routes of the module, under `/blogs` */
const routes: Routes = [
  {
    path: '',
    data: { breadcrumb: 'blogs.nav.title' },
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./pages/blog-list/blog-list.page'),
      },
      {
        path: 'new',
        canMatch: [authorizedGuard({ permissions: BlogsPermissions.Write })],
        data: { breadcrumb: 'blogs.form.new_title' },
        loadComponent: () => import('./pages/blog-form/blog-form.page'),
      },
      {
        path: ':blogId',
        data: { breadcrumb: blogTitleBreadcrumb },
        children: [
          {
            path: '',
            pathMatch: 'full',
            loadComponent: () => import('./pages/blog-detail/blog-detail.page'),
          },
          {
            path: 'edit',
            canMatch: [authorizedGuard({ permissions: BlogsPermissions.Write })],
            data: { breadcrumb: 'blogs.form.edit_title' },
            loadComponent: () => import('./pages/blog-form/blog-form.page'),
          },
        ],
      },
    ],
  },
];

export default routes;
```

The routes are now inside a first one, without a path: it gives “Blogs” to every page of the module.

The name is a translation key, or a function when it depends on the page. This one is the title of
the blog:

> libs/modules/blogs/feature/src/blog-title.breadcrumb.ts

```typescript
import { BreadcrumbResolver } from '@mgremy/core/modules';

import { inject } from '@angular/core';
import { BlogsApi } from '@libs/blogs/data-access';
import { map } from 'rxjs';

/** Title of the blog of the page. Silent when it fails: the page tells the user */
export const blogTitleBreadcrumb: BreadcrumbResolver = (route) =>
  inject(BlogsApi)
    .getById(route.params['blogId'], () => 'handled')
    .pipe(map((blog) => blog.title));
```

`() => 'handled'` hides the error: the page loads the same blog, and already tells the user.

## The global search

The search of the top bar asks each module for its results. A module answers with one class:

> libs/modules/blogs/feature/src/blogs.search.ts

```typescript
import { SearchContext, SearchProvider, SearchResult } from '@mgremy/core/modules';

import { inject, Injectable } from '@angular/core';
import { BlogsApi } from '@libs/blogs/data-access';
import { map, Observable } from 'rxjs';

/** Searches the blogs with the `/search` endpoint of the module: the back chooses what matches */
@Injectable()
export default class BlogsSearchProvider implements SearchProvider {
  private readonly _api = inject(BlogsApi);

  readonly label = 'blogs.nav.title';

  search(query: string, { scope }: SearchContext): Observable<SearchResult[]> {
    return (
      this._api
        // The search shows the failure in the group of the module
        .search(query, scope === 'global' ? 5 : 20, () => 'handled')
        .pipe(map((items) => items.map(({ id, title }) => ({ title, link: ['/blogs', id] }))))
    );
  }
}
```

and one line in its descriptor, already shown above:

```typescript
search: () => import('./blogs.search'),
```

- `label` is the title of the results of the module.
- `scope` is `global` when the user searches everywhere, `module` when they search in the current
  module only. Give fewer results in the first case.
- Each result has a `title`, a `link`, and a `description` if you want a second line.
- The class can inject the services of `blogs.providers.ts`.
- After 3 seconds without an answer, the shell shows that the search of this module has failed. The
  other modules are not affected.

It calls the [search of the back](/trellis/back/module/endpoints#the-search), as the native modules
`users` and `roles` do with theirs.

What the shell does with all this is in [modules](/trellis/front/packages/modules).
