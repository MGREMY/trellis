---
name: Modules
order: 8
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/modules'
---

# Modules

**@mgremy/core/modules** splits an application into modules loaded on demand. The back tells which
ones are active (`GET /api/modules`, a list of ids), the requirements tell what each user sees.

## Declaring a module

A module is a light descriptor: its code is only reached through `import()`.

> posts/feature/module.ts

```typescript
export const POSTS_MODULE: AppModule<AppRequirement> = {
  id: 'posts',
  requires: ['blogs'],
  requirement: { permissions: 'posts:read' },
  providers: () => import('./posts.providers'),
  routes: () => import('./posts.routes'),
  nav: [{ label: 'posts.nav.title', path: 'posts', section: 'content', order: 20 }],
  translations: {
    'en-US': () => import('./i18n/en-US.json'),
    'fr-FR': () => import('./i18n/fr-FR.json'),
  },
};
```

A loaded file gives its content (routes, providers, component, class) as its default export, or the
loader returns the content itself.

| Property        | Role                                                                                     |
| --------------- | ---------------------------------------------------------------------------------------- |
| `id`            | The same as on the back; also its first URL segment and the prefix of its translations   |
| `requires`      | Modules it cannot work without: it is inactive when one of them is                       |
| `optional`      | Modules it uses when they are active                                                     |
| `requirement`   | Access to the whole module, inherited by its navigation, slots, search and notifications |
| `providers`     | Services shared by its pages, its search and its notifications                           |
| `routes`        | Its pages, mounted under `/<id>`                                                         |
| `nav`           | Its entries in the navigation                                                            |
| `translations`  | Files by language, placed under the id of the module: they do not repeat it              |
| `slots`         | What it adds to the pages of other modules                                               |
| `search`        | Class implementing `SearchProvider`                                                      |
| `notifications` | Class implementing `NotificationHandler`                                                 |

`id` and `routes` are the only required ones. Without a file for the current language, the first
language of `translations` is used.

The services of `providers` have one instance per session, created at its first use: classes or
`{ provide }` objects only, neither `EnvironmentProviders` nor `multi` providers. A service used by
a single page goes on its route.

## Configuration

> app.config.ts

```typescript
providers: [
  provideAppModules({ modules: [BLOGS_MODULE, POSTS_MODULE] }),
  provideTranslation(() => ({ languages, sources: [httpSource(), ...moduleSources()] })),
];
```

> app.routes.ts

```typescript
export const appRoutes: Routes = [
  {
    path: '',
    canMatch: [authenticatedGuard],
    component: Layout,
    children: [
      { path: 'forbidden', component: Forbidden },
      moduleRoutes(),
      { path: '**', component: NotFound },
    ],
  },
];
```

Each module is mounted under `/<id>`. An inactive module gives the 404 page, a missing right the
forbidden page; the code of the module is not downloaded in both cases. **moduleRoutes()** goes
before the `**` route and under **authenticatedGuard**: no module is active for an anonymous user.

The application does not start when the list of the active modules cannot be loaded, when two
modules have the same id, or when a module has translations without **provideTranslation()**. The
`activeModules` option of **provideAppModules()** loads the list from elsewhere than
`GET /api/modules`.

## Using another module

```typescript
private readonly _modules = injectActiveModules();
protected readonly showPosts = computed(() => this._modules.isActive('posts'));
```

**moduleActiveGuard('posts')** does the same for a route, in `canMatch`.

## Slots

A page declares a place, the other modules fill it. The slot is in the `model` library of the module
that owns the page, and only needs **@mgremy/core/models**.

```typescript
// blogs/model
export const BLOG_DETAIL_TABS = defineSlot<{ blogId: string }>('blogs.detail.tabs');

// posts/feature/module.ts
slots: [
  contribute(BLOG_DETAIL_TABS, {
    label: 'posts.tab.title',
    order: 20,
    component: () => import('./blog-posts-tab'),
  }),
];

// blogs/feature, the page
protected readonly tabs = injectSlot(BLOG_DETAIL_TABS);
```

```html
@for (tab of tabs(); track tab) {
<ng-container
  [slotOutlet]="tab"
  [slotOutletContext]="{ blogId: blogId() }" />
}
```

The inputs of the component receive the properties of the context that have the same name. An input
that the context does not have must accept `undefined`.

## Search and notifications

```typescript
// posts/feature/posts.search.ts
@Injectable()
export default class PostsSearch implements SearchProvider<AppRequirement> {
  private readonly _api = inject(PostsApi); // one of the `providers` of the module
  readonly label = 'posts.nav.title';

  search(query: string, { signal }: SearchContext): MaybeAsync<SearchResult[]> {
    return this._api.search(query, signal); // a `title`, a `link`, an optional `description`
  }
}

// posts/feature/posts.notifications.ts
@Injectable()
export default class PostsNotifications implements NotificationHandler {
  render({ type }: NotificationEnvelope): RenderedNotification | null {
    return type === 'post-commented' ? { title: 'posts.commented', link: '/posts' } : null;
  }
}
```

A handler can also react to a new notification with **onReceive()**, whatever the current page.

Both are created once per session, at their first use, outside the routes of their module: they can
inject the `providers` of the module, not a service provided by one of its routes.

## For the layout

| Function                         | Result                                                                            |
| -------------------------------- | --------------------------------------------------------------------------------- |
| `injectNav()`                    | Entries the user can see, as a tree sorted by `order`, without the empty groups   |
| `injectBreadcrumb()`             | Path to the page, from the `data.breadcrumb` of the routes (a text or a resolver) |
| `injectCurrentModule()`          | Module of the current page                                                        |
| `injectNotificationDispatcher()` | Gives a notification to the handler of its module, which returns what to display  |
| `injectSearchProviders()`        | Modules that can be searched, and their providers, loaded by the first search     |
