# Core

> **Read this when** you touch a factory, a service, a guard, a pipe, a resolver, a validator, a
> model or a utility of `@mgremy/core`.

## Entry points

| Entry point                | Content                                                                                                                                          |
| -------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------ |
| `@mgremy/core`             | `createAuth`, `createAuthorization`, `createConfig`, `createErrorHandling`, `paginated`, the guards and interceptors, storage, theme, `uniqueId` |
| `@mgremy/core/translation` | `provideTranslation`, `httpSource`, `TranslationService` (needs the optional peer `@ngx-translate/core`)                                         |
| `@mgremy/core/modules`     | The module mechanism: `provideAppModules`, `moduleRoutes`, navigation, breadcrumb, slots, notifications, search                                  |
| `@mgremy/core/pipes`       | `arrayFilter`, `localizedDate`, `enumKeyValuePair`, `firstLetterUpper`                                                                           |
| `@mgremy/core/resolvers`   | `paramResolver`                                                                                                                                  |
| `@mgremy/core/validators`  | `controlMatchValidator`                                                                                                                          |
| `@mgremy/core/models`      | Zod schemas of the contracts of the platform (leaf)                                                                                              |
| `@mgremy/core/types`       | Form typing helpers                                                                                                                              |
| `@mgremy/core/utils`       | `MaybeAsync`, `toPromise`, `hasProperty`, `toURLSearchParams`, `zParse` (leaf)                                                                   |

Layers, with no cycle: `models` and `utils` are leaves, the primary entry point imports them, and
`pipes`, `translation` and the other entry points import the primary one. The primary entry point
never imports ngx-translate: only `@mgremy/core/translation` does.

The models follow the API of the backend template (`my-app_back`): change them together.

## Factories

The authentication, the authorization, the configuration and the error handling are not services of
the library: they are created by the application, which gives their types (the user, the
requirements, the configuration schema, the error). Each factory returns the `provide*` function,
the `inject*` function and, where it applies, the guards, all typed by the application. The
application calls them once in a file (`platform.ts` in a generated application) and imports the
results from there.

```typescript
export const { loadConfig, provideConfig, injectConfig } = createConfig({ schema, environment });
export const auth = createAuth({ parse: UserSchema.parse });
export const authorization = createAuthorization(auth, { permissions: () => ... });
export const { provideErrorHandling } = createErrorHandling({ parse, notify });
```

- A token (`AUTH_SERVICE`, `AUTHORIZATION_SERVICE`) gives its type to the factory; generic code (the
  guards exported untyped, a library) injects the token, an application injects through its
  `inject*`.
- Work needed before the first render (loading the user, the permissions, the language) runs in an
  app initializer on `whenReady()`, which is memoized: every initializer depending on the user
  shares the same load.
- Everything handed to a factory (`client`, `permissions`, `notify`, the sources of the
  translations) runs in an injection context and may return a value, a promise or an Observable
  (`MaybeAsync`).
- The remaining services (storage, theme) keep the interface, token and `provide*Config()` shape:
  `useClass` on the token, never `providedIn: 'root'`, options with a `service` to replace the
  implementation.

### Configuration

`createConfig({ schema, environment })` returns `loadConfig`, `provideConfig` and `injectConfig`.
The environment and `assets/config.json` share the same keys; the runtime value wins unless it is
empty or still a `${...}` placeholder. The merged result is validated once and deep-frozen. The
library imposes no key.

### Authentication

The authentication goes through a BFF (Backend For Frontend): the session is an HttpOnly cookie, the
browser never holds a token. `createAuth({ client, parse, service })` defaults to `bffClient()`:
`/bff/user` (401 is anonymous, any other failure stops the startup) and `/bff/login`. The XSRF names
of Angular are those of the BFF: the application does not configure them. `bffInterceptor` (after
`errorInterceptor`) sends a 401 to the login and retries once a request refused for its CSRF token.
The user has no roles: what a user may do is the authorization's business.

### Authorization

`createAuthorization(auth, { permissions, handlers, forbiddenUrl })`: a requirement is an object
(keys are AND-ed), an array of objects (OR) or a function of the user. Each key is checked by the
handler of the same name (`defaultHandlers` has `permissions`); a missing handler, a handler that
throws, an anonymous user or an empty requirement is denied. The requirement type only accepts the
keys of the handlers (`RequirementOf<typeof authorization>`).

### Guards

`authenticatedGuard`, `anonymousGuard(options?)` and `authorizedGuard(requirement, options?)` take
no argument at call time, so they fit `canMatch` (to be preferred: the code of the route is not
downloaded) and `canActivate`. An anonymous user goes to the login, then comes back; a signed-in
user lacking a right is sent to the forbidden page with `skipLocationChange`: a direct load of
`/blogs` keeps its URL, a click inside the application keeps the URL of the previous page.

### Errors

`createErrorHandling({ parse, notify })`, `errorInterceptor`, `onApiError(handler)` and
`hasErrorCode`. The handler of the request runs first and may return `'handled'`; otherwise `notify`
runs. A `parse`, handler or `notify` that fails is logged and never replaces the HTTP error, which
is always rethrown. The back errors are RFC 9457 problems with a stable `code`: the API is not
localized, the front translates the codes.

### Pagination

`paginated({ stream | loader | resource, toParams, toPage, initial })` is a list state (`page`,
`pageSize`, `sort`, `filters`, `items`, `totalPages`, `isLoading`, `error`, `toggleSort`, `reload`).
The library imposes no request or response format: the application maps them in `toParams` and
`toPage`. The pagination models of the back are application code.

### Translation

The primary entry point only has the contracts (`TRANSLATION_SERVICE`, `ITranslationService`,
`TranslationSource`, `CURRENT_LOCALE`), so that the pipes work without ngx-translate.
`provideTranslation(options | () => options)` of `@mgremy/core/translation` takes the languages and
`sources`, run in parallel and deep-merged in order; `httpSource()` loads `i18n/<lang>.json` without
the interceptors.

### Contracts

`@mgremy/core/models` holds Zod schemas (`BffUserSchema`, `ZProblemDetails`, `PlatformErrors`,
`isoDate`, `PermissionsSchema`, `ActiveModulesSchema`, `NotificationEnvelopeSchema`, `UserSchema`,
`RoleSchema`, `defineSlot`): types are inferred from them, with `isoDate` as the codec of the dates.

### Modules

`@mgremy/core/modules` runs a modular application; `apps/sandbox-front` is its reference use
([sandboxes](sandboxes.md)).

- An `AppModule` is a light descriptor of the main bundle: everything else goes through `import()`.
  `provideAppModules()` declares the modules of the build, under `APP_MODULES`.
- `ModuleRegistry` (internal) is the only place deciding what is active: declared, returned by
  `GET /api/modules`, and every `requires` active. It loads once the user is known, and a failure
  stops the startup. An anonymous user has no active module: `moduleRoutes()` goes under
  `authenticatedGuard`.
- The navigation, the slots, the search and the notifications start from `registry.accessible()`,
  which applies the `requirement` of the module: an entry can only add to it.
- An inactive module does not match (404), and this is checked before its requirement.
- The entry point never imports `@mgremy/core/translation`: `moduleSources()` only returns
  `TranslationSource` functions.
- `defineSlot` is in `@mgremy/core/models`: the `model` library of a module declares a slot without
  depending on the mechanism.
- Notification handlers and search providers are created once, outside the routes: they do not see
  the services provided by the routes of their module.

## Documentation

Each entry point has its page in `apps/documentation/src/content/documentation/core/`: update it
with the API.
