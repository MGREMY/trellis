# Modules (front)

> **Read this when** you touch `@mgremy/core/modules`: the declaration or the activation of the
> modules, their routes, the navigation, the breadcrumb, the slots, the search or the notifications.

The concept of module, its id and its activation are described in [modules](../common/modules.md);
this page is how the front implements it.

```
modules/src/lib/
├── registry/        AppModule, provideAppModules, ModuleRegistry, resolveActiveModules,
│                    injectActiveModules, ModuleScope, moduleSources
├── routing/         moduleRoutes, moduleActiveGuard, injectCurrentModule, injectBreadcrumb
├── navigation/      NavItem, injectNav
├── slots/           contribute, injectSlot, SlotOutlet
├── search/          SearchProvider, injectSearchProviders
├── notifications/   NotificationHandler, injectNotificationDispatcher
├── by-order.ts      sort by `order`, shared by the navigation and the slots
└── testing.ts       helpers of the specs
```

## Declaration

An `AppModule` is the descriptor of a module: its `id`, `requires`, `optional`, `requirement`, and
what it adds (`routes`, `nav`, `slots`, `translations`, `search`, `notifications`). It is part of
the main bundle: everything heavier than a text goes through an `import()`.

Every loader (`providers`, `routes`, `search`, `notifications`, `translations`, the `component` of a
slot) is a `Loader<T>`: it gives the value, or a file whose default export is the value. A file
loaded this way has a default export, so that the loader is only `() => import('./blogs.routes')`,
as the `loadComponent` of the router.

```typescript
provideAppModules({
  modules: [USERS_MODULE, BLOGS_MODULE, POSTS_MODULE],
  activeModules: () => inject(HttpClient).get<string[]>('/api/modules'), // the default
});
```

- `modules` are the modules of the build, active or not, under `APP_MODULES`.
- `activeModules` loads the ids enabled on the back, `GET /api/modules` by default. It runs in an
  injection context, once per session: the application may read a fixed list, its configuration or
  another endpoint instead.
- The startup fails when the list cannot be loaded, when two modules have the same id, or when a
  module has translations without `provideTranslation()`.

## Activation

`ModuleRegistry` (internal) is the only place deciding what is active:

- a module is active when it is declared, enabled, and every module it `requires` is active,
  transitively (`resolveActiveModules`). A required module is never enabled by the one requiring it;
  a cycle of `requires` is logged and its modules left out;
- a native module (core on the back: `users`, `roles`, `notifications`) is always active, and is
  listed in `requires` or `optional` like any other: it documents the dependency;
- a module enabled on the back but missing from the build is logged;
- the list is loaded once the user is known, before the first render. An anonymous user has no
  active module. A new session starts without the list, and a late answer goes to the session that
  asked for it;
- `accessible()` is the active modules whose `requirement` the user meets. The navigation, the
  slots, the search and the notifications start from it: an entry can only add to the requirement of
  its module, never loosen it.

`injectActiveModules()` gives `modules`, `isActive(id)` and `whenReady()` to the application.

## Routes

`moduleRoutes()` returns one route holding every declared module under `/<id>`, loaded by its
`routes`. Place it under `authenticatedGuard` and before the `**` route.

- `moduleActiveGuard(id)` runs first: an inactive module does not match (404), even for a user who
  lacks its requirement. Then `authorizedGuard(requirement)` shows the forbidden page. The code of
  the module is not downloaded in both cases.
- `moduleActiveGuard(id)` also fits a route of another module that only exists with this one
  (`:id/posts` in the blogs routes).
- `injectCurrentModule()` is the active module of the current page, from the first segment of the
  URL.
- `injectBreadcrumb()` reads the `data.breadcrumb` of the route and of its parents: a translation
  key, a text or a `BreadcrumbResolver`, run with the injector of the route. A label is kept while
  it is resolved again, and the late answer of a page that was left changes nothing.

## Navigation and slots

- `nav` entries (`NavItem`) have a translation key, a `path` or `children`, a `section`, an `order`
  and a `requirement`. `injectNav()` keeps the entries of the accessible modules that the user can
  see, sorts each level by `order`, and removes a group left without any entry.
- `icon` is a string that the library never reads: its meaning is the shell's. With ng-icons, the
  simplest is the SVG itself: the module imports the constant of its icon (`heroBookOpen` is the SVG
  text, a few hundred bytes in the main bundle) and the shell renders
  `<ng-icon [svg]="item.icon" />`, with nothing to register. A name
  (`<ng-icon [name]="item.icon" />`) needs the shell to register every icon of every module with
  `provideIcons`.
- A slot is a place of a page where other modules add something. The module owning the page declares
  it with `defineSlot<TContext>(id)` in its `model` library (`@mgremy/core/models`), so that the
  others depend on its contracts only. A module contributes with `contribute(slot, options)` in its
  `slots`; the page reads them with `injectSlot(slot)` and renders each one with `SlotOutlet`.
- `contribute` refuses at compile time a component with an input that the context of the slot cannot
  fill (`inputsNotFilledByTheSlot`). `SlotOutlet` loads the component when it is rendered and sets
  the inputs named after the properties of the context; an input the context never had keeps its
  default value.

## Services of a module

`providers` loads the services shared by everything of the module: its pages, its search and its
notifications. One instance of each, per session.

```
application injector
├── module injector (blogs)   BlogsClient, BlogsStore: the instances
│   ├── BlogsSearch           created in a child: inject(BlogsStore) → the instance
│   └── BlogsNotifications
└── route /blogs              relays: BlogsStore → module injector
    └── pages                 inject(BlogsStore) → the same instance
```

- `ModuleRegistry` gives each module a `ModuleScope` per session. Its injector is created at the
  first use of the module (a navigation, a search, a notification): the `import()` of `providers`
  runs then, never at the startup, and only for an accessible module. Each instance is still only
  created at its first `inject()`.
- The search provider and the notification handler are created in a child of that injector, once per
  session.
- The router gives a route the injector of its parent route, never the one of the module: the pages
  cannot reach it directly. `moduleRoutes()` wraps the routes of the module in a route providing,
  for each token of `providers`, `{ provide: token, useFactory: () => moduleInjector.get(token) }`.
  A page writes `inject(BlogsStore)` as anywhere else.
- When the session changes, the scopes are destroyed (`ngOnDestroy` of the services) and the next
  session starts new ones: the user that comes next may not have the same modules.

Limits, and how to live with them:

- **`Provider[]` only.** To relay a token, the library reads it in the list: a class or a
  `{ provide }` object. `EnvironmentProviders` (`makeEnvironmentProviders`, the `provideXxx()` of a
  third-party library) are opaque and cannot be relayed, so the type refuses them. Such providers go
  on a route of the module (seen by its pages only) or in the application.
- **No `multi` provider.** A `multi` token is relayed as a whole, with the values of the module
  only: the services shared by a module are single instances.
- **Pages keep their instances until the page is reloaded.** The router keeps the injector of a
  loaded route for the life of the application, and it caches what the relay returned. With the BFF
  client, every change of user leaves the page (login, logout, expired session): nothing is kept. An
  `AuthClient` staying on the page (a popup) must reload the page after a change of user.
- **A service of a single page** is not in `providers`: it goes on the route of that page, as usual.

## Search and notifications

- `search` and `notifications` load a class: a `SearchProvider` or a `NotificationHandler`. It is
  created at its first use, once per session, in the scope of its module: it injects the services of
  `providers`. A failure is not kept, the next use tries again.
- `injectSearchProviders()` gives the ids of the modules that can be searched, known without loading
  anything, and loads the providers whose requirement is met. One that fails is logged and left out.
- `injectNotificationDispatcher()` sends a notification to the handler of its module, when the
  module is accessible: `receive` lets the module react (`onReceive`) then describes it, `render`
  only describes a stored one. A failure is logged and gives `null`.

## Translations

`moduleSources()` gives one `TranslationSource` per module having `translations`, to add to
`provideTranslation`. The translations of an active module are placed under its id: a module writes
`title`, the application reads `blogs.title`. A language the module does not have falls back on the
first one it declares, with a warning in development.

## A front module

A module is a set of libraries, so that the other modules only see its contracts:

| Library       | Content                                                                      | Seen by         |
| ------------- | ---------------------------------------------------------------------------- | --------------- |
| `model`       | types and Zod schemas, error codes copied from the back, its slots           | every module    |
| `data-access` | the client of its API, each call taking an `onError` passed to `onApiError`  | the module      |
| `feature`     | routes, pages, error handler, the services and stores of the module, `i18n/` | the module      |
| module        | the descriptor `X_MODULE`: ids, nav, slots, and `import()` of the rest       | the application |

- The services shared by a module (its client, its stores) are in its `providers`, never at the
  root: they are only loaded when the module is used, and destroyed with the session. A service of a
  single page goes on the route of that page. A module uses the providers of the application
  (`HttpClient`, the auth) but never creates root providers.
- The descriptor imports nothing heavy: a component or a service imported there lands in the main
  bundle, active or not.
- The application only lists the descriptors in `provideAppModules`.

## Recipes

### Adding a module

`nx g @mgremy/plugin:module <id> --app <app-name>` writes an empty one, already declared in the
application. A complete module is three libraries under `libs/modules/<id>/`:

1. `model`: its schemas, its error codes and permissions copied from the back, the slots of its
   pages.
2. `data-access`: the client of its API (`@Injectable()`, never `providedIn: 'root'`), each call
   taking an `onError`.
3. `feature`: the files loaded by the descriptor, each with a default export, the pages in their
   folder (`pages/blog-list/blog-list.page.{ts,html}`), and the translations without the prefix of
   the id.

   ```typescript
   // blogs.providers.ts: shared by the pages, the search and the notifications
   const blogsProviders: Provider[] = [BlogsApi, BlogsStore];
   export default blogsProviders;

   // blogs.routes.ts
   const routes: Routes = [
     { path: '', loadComponent: () => import('./pages/blog-list/blog-list.page') },
     {
       path: ':blogId',
       data: { breadcrumb: blogTitle },
       loadComponent: () => import('./pages/blog-detail/blog-detail.page'),
     },
   ];
   export default routes;
   ```

   Its descriptor, in `module.ts`, with only `import()` beside the texts:

   ```typescript
   export const BLOGS_MODULE: AppModule<AppRequirement> = {
     id: 'blogs', // the id of the back
     requires: ['users'],
     requirement: { permissions: 'blogs:read' },
     providers: () => import('./blogs.providers'),
     routes: () => import('./blogs.routes'),
     nav: [{ label: 'blogs.nav.title', path: 'blogs', icon: heroBookOpen, order: 10 }], // its SVG
     translations: {
       'en-US': () => import('./i18n/en-US.json'),
       'fr-FR': () => import('./i18n/fr-FR.json'),
     },
     search: () => import('./blogs.search'),
   };
   ```

4. Its line in `provideAppModules({ modules: [..., BLOGS_MODULE] })`.
5. Check that the application starts with the module enabled and disabled on the back.

### The shell

The layout of the application reads what the modules give:

```typescript
protected readonly nav = injectNav();                 // entries the user can see
protected readonly breadcrumb = injectBreadcrumb();   // pages from the root to the current one
protected readonly currentModule = injectCurrentModule();
private readonly _search = injectSearchProviders();
private readonly _notifications = injectNotificationDispatcher();
```

The labels are translation keys: the shell translates them. The search and the notifications only
load the classes of the modules when they are used.

### A slot

The module owning the page declares the slot in its `model` library and shows it; another module
adds to it.

```typescript
// blogs/model: the place, typed by its context
export const BLOG_DETAIL_TABS = defineSlot<{ blogId: string }>('blogs.detail.tabs');

// blogs/feature: the page
protected readonly tabs = injectSlot(BLOG_DETAIL_TABS);
// @for (tab of tabs(); track tab) {
//   <ng-container [slotOutlet]="tab" [slotOutletContext]="{ blogId: blogId() }" />
// }

// posts module: its descriptor
slots: [
  contribute(BLOG_DETAIL_TABS, {
    label: 'posts.tab.title',
    order: 20,
    component: () => import('./blog-posts-tab/blog-posts-tab'), // default export, input blogId
  }),
],
```

The posts tab only shows when the posts module is active and its requirement met; the blogs module
knows nothing of it.

### Search and notifications

A module gives a class, loaded at the first use, as the default export of its file. The search sends
the text to the `/search` endpoint of the module: the back decides what matches, the front builds
the links.

```typescript
@Injectable()
export default class BlogsSearch implements SearchProvider {
  readonly label = 'blogs.search.title';
  private readonly _api = inject(BlogsApi); // from the providers of the module

  search(query: string, { scope }: SearchContext) {
    return this._api.search(query, scope === 'global' ? 5 : 20, () => 'handled').pipe(
      map((items) => items.map(({ id, title }) => ({ title, link: ['/blogs', id] })))
    );
  }
}

@Injectable()
export default class BlogsNotifications implements NotificationHandler {
  private readonly _store = inject(BlogsStore); // the instance the pages show

  render(notification: NotificationEnvelope): RenderedNotification | null {
    const payload = notification.payload as { blogId: string; title: string };

    switch (notification.type) {
      case 'blog-commented':
        return {
          title: 'blogs.notifications.commented', // translated by the shell, with its params
          params: { title: payload.title },
          link: ['/blogs', payload.blogId],
        };
      case 'blog-reindexed':
        return null; // technical event: nothing to show
      default:
        return null;
    }
  }

  // Only for a new notification, whatever the current page
  onReceive(notification: NotificationEnvelope): void {
    if (notification.type === 'blog-commented') this._store.increment();
  }
}

// descriptor
search: () => import('./blogs.search'),
notifications: () => import('./blogs.notifications'),
```

The shell gives each notification to `receive` when it arrives (the real-time connection) and to
`render` for the stored list: the module turns its own `type` and `payload` into a text and a link,
which the shell displays.

Such a class is created in the scope of its module: it injects the services of `providers`, the same
instances as the pages, but not the services provided on a route.

### Another source of the active modules

```typescript
provideAppModules({ modules, activeModules: () => ['users', 'blogs'] }); // no back
provideAppModules({ modules, activeModules: () => injectConfig().modules }); // the configuration
```

The list is still validated, resolved with the `requires`, and loaded once the user is signed in.

## Pitfalls

- A module with a `requirement` without `provideAuthorization()` is denied everywhere, with one
  error logged.
- A class imported by the descriptor instead of through `import()` is in the main bundle.
- A service provided on a route of a module, instead of its `providers`, is not seen by its
  `SearchProvider` or `NotificationHandler`, and the pages get other instances than them.
- A `provideXxx()` of a library does not compile in `providers`: it goes on a route or in the
  application ([services of a module](#services-of-a-module)).
- With an `AuthClient` staying on the page, a change of user without a reload leaves the pages with
  the services of the previous user.
