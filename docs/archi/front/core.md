# Core

> **Read this when** you touch a factory, a service, a pipe, a resolver, a validator, a model or a
> utility of `@mgremy/core`, or add an entry point to it.

`@mgremy/core` is what a modular application needs besides its components. The authentication and
the authorization have their own page ([auth](auth.md)), and so do the modules
([modules](modules.md)).

## Entry points

| Entry point                | Content                                                                                                            |
| -------------------------- | ------------------------------------------------------------------------------------------------------------------ |
| `@mgremy/core`             | `createConfig`, `createErrorHandling`, `errorInterceptor`, `onApiError`, storage, theme, the translation contracts |
| `@mgremy/core/auth`        | `createAuth`, `createAuthorization`, the guards, `bffClient`, `bffInterceptor` ([auth](auth.md))                   |
| `@mgremy/core/modules`     | `provideAppModules`, `moduleRoutes`, navigation, breadcrumb, slots, search, notifications ([modules](modules.md))  |
| `@mgremy/core/translation` | `provideTranslation`, `httpSource`, `TranslationService` (needs the optional peer `@ngx-translate/core`)           |
| `@mgremy/core/models`      | Zod schemas of the contracts of the platform, `PlatformErrors`, `isoDate`, `defineSlot` (leaf)                     |
| `@mgremy/core/utils`       | `MaybeAsync`, `toPromise`, `hasProperty`, `zParse` (leaf)                                                          |
| `@mgremy/core/pipes`       | `arrayFilter`, `localizedDate`, `enumKeyValuePair`, `firstLetterUpper`                                             |
| `@mgremy/core/resolvers`   | `queryParamResolver`                                                                                               |
| `@mgremy/core/validators`  | `controlMatchValidator`                                                                                            |
| `@mgremy/core/types`       | `FormType`, the typed form model of an object                                                                      |

Layers, with no cycle:

```
models, utils (leaves)
   ▲
@mgremy/core ◄── auth ◄── modules
   ▲
translation, pipes, resolvers, validators, types
```

- `models` and `utils` import no other entry point.
- The primary entry point never imports ngx-translate: it only holds the contracts of the
  translation, so that the pipes work without it. Only `@mgremy/core/translation` imports it.
- `modules` never imports `@mgremy/core/translation`: it only gives `TranslationSource` functions.

The models follow the API of the back: `PlatformErrors` mirrors `PlatformConstants.Errors`, the
schemas mirror the platform endpoints. Change them together.

## Factories

The configuration, the error handling, the authentication and the authorization are not services of
the library: the application creates them, with its own types (the configuration schema, the error,
the user, the requirements). Each factory returns its `provide*` function, its `inject*` function
and, where it applies, its guards, all typed by the application. The application calls them once, in
one file (`platform.ts` in a generated application), and imports the results from there.

```typescript
export const { loadConfig, provideConfig, injectConfig } = createConfig({ schema, environment });
export const { provideErrorHandling } = createErrorHandling({ parse, notify });
export const auth = createAuth({ parse: UserSchema.parse });
export const authorization = createAuthorization(auth, { permissions: () => ... });
```

- A factory takes an options interface named after it (`CreateConfigOptions`,
  `CreateErrorHandlingOptions`, `CreateAuthOptions`...). A `provide*` function with options takes
  `Provide*Options` (`ProvideTranslationOptions`, `ProvideAppModulesOptions`).
- Everything given to a factory or a `provide*` function that loads something (`client`,
  `permissions`, `activeModules`, the translation sources, `notify`) runs in an injection context
  and may return a value, a promise or an Observable (`MaybeAsync`).
- Work needed before the first render (the user, the permissions, the active modules, the language)
  runs in an app initializer: a failure stops the startup.
- A `provide*` function holding an app initializer returns `EnvironmentProviders`: it only fits the
  providers of the application, never those of a component.
- The application gets the defaults and every hook to change them: a generated application uses the
  defaults, an option (`service`, `client`, `activeModules`...) replaces one part.

## Configuration

`createConfig({ schema, environment })` returns `loadConfig`, `provideConfig` and `injectConfig`.

- One schema for the build-time environment and the runtime `assets/config.json`, which share the
  same keys. The library imposes no key.
- The runtime value wins, unless it is empty or still a `${...}` placeholder (dev server, unset
  container variable): the environment value then applies, nested objects included.
- The merged result is validated once and deep-frozen.
- `loadConfig()` runs before the bootstrap, with `fetch` (there is no `HttpClient` yet) and
  `cache: 'no-cache'`, so that a redeployment is seen at the next load.

## Errors

`createErrorHandling({ parse, notify })` with `errorInterceptor`, `onApiError(handler)` and
`hasErrorCode(error, code)`.

1. `parse` turns the response into the error of the application (`ProblemDetailsSchema` extended by
   the application).
2. The handler given to the request by `onApiError` runs; `'handled'` stops the chain.
3. Otherwise `notify` runs, in an injection context, and is not awaited.

The HTTP error is always rethrown, the very same instance. A `parse`, handler or `notify` that fails
is logged and never replaces it; when `parse` fails, the rest receives `undefined`. `onApiError`
accepts no handler, so that a data-access passes on the `onError` it received, given or not. The
back errors are RFC 9457 problems with a stable `code` and `params`: the front translates the codes
([modules](../common/modules.md#errors)).

## Storage and theme

The two remaining services keep the interface, token and `provide*` shape: `useClass` on the token,
never `providedIn: 'root'`, and a `service` option to replace the implementation.

- `provideStorage()`: `STORAGE_SERVICE`, `localStorage` by default. `clear()` empties the whole
  storage of the origin: the application decides when.
- `provideTheme()`: `THEME_SERVICE`, needs `provideStorage()`. The stored theme, or the system
  preference, is applied before the first render: the `dark` or `light` class on `<html>`.

## Translation

The primary entry point holds the contracts: `TRANSLATION_SERVICE`, `ITranslationService`,
`TranslationSource` and `CURRENT_LOCALE` (the current language, `LOCALE_ID` without translations).

`provideTranslation(options | () => options)` of `@mgremy/core/translation`:

- `languages` (at least one, or the startup fails), `defaultLanguage`, `sources`, `service`;
- the sources run in an injection context, in parallel, and are deep-merged in order; `httpSource()`
  loads `i18n/<lang>.json` without the interceptors of the application;
- the initial language is the stored one, then the default one, then the first one;
- a language is only applied (signal, storage, `<html lang>`) once its translations are loaded, and
  the last selection wins.

`localizedDate` follows `CURRENT_LOCALE`: it is impure, and only creates a new `DatePipe` when the
locale changes.

## Small entry points

- `models`: the schemas of the platform endpoints (`BffUserSchema`, `ActiveModulesSchema`,
  `PermissionsSchema`, `UserSchema`, `RoleSchema`, `NotificationEnvelopeSchema`), extended by the
  application. A schema is suffixed `Schema` and its type inferred from it. `isoDate` is the codec
  of the dates of the API.
- `utils`: `toPromise` turns a `MaybeAsync` into a promise (the first value of an Observable),
  `zParse(schema)` validates the responses of a stream.
- `resolvers`, `validators`, `types`, `pipes`: small generic helpers, kept for the applications even
  when the repository does not use them.

## Recipes

### Configuration

```typescript
// platform.ts
export const { loadConfig, provideConfig, injectConfig } = createConfig({
  schema: z.object({ apiUrl: z.string(), defaultLanguage: z.string() }),
  environment, // src/environments/environment.ts: the values of the build
});

// main.ts: loaded before the bootstrap
loadConfig().then((config) =>
  bootstrapApplication(App, { providers: [...appConfig.providers, provideConfig(config)] })
);
```

`assets/config.json` has the same keys, with placeholders replaced when the container starts:

```json
{ "apiUrl": "${API_URL}", "defaultLanguage": "${DEFAULT_LANGUAGE}" }
```

On the dev server, or for a variable left unset, the placeholder stays as is: the environment value
applies. A value of the wrong type stops the startup with the error of the schema.

### HTTP errors

The application decides once how an error is parsed and told; a request may react first.

```typescript
// platform.ts
export const ApiProblemSchema = ProblemDetailsSchema.extend({ code: z.string().optional() });
export type ApiProblem = z.output<typeof ApiProblemSchema>;

export const { provideErrorHandling } = createErrorHandling({
  parse: (response) => ApiProblemSchema.safeParse(response.error).data,
  notify: (error, response) => {
    if (response.status === 401) return; // bffInterceptor goes to the login
    inject(Toasts).error(error?.code ?? 'errors.unknown');
  },
});

// app.config.ts: errorInterceptor first, so that a request saved by bffInterceptor is not notified
provideHttpClient(withInterceptors([errorInterceptor, bffInterceptor])),
provideErrorHandling(),

// a data-access: the caller chooses the reaction
getBlog(id: string, onError?: ApiErrorHandler<ApiProblem>) {
  return this._http.get(`/api/blogs/${id}`, { context: onApiError(onError) });
}

// a page: a missing blog is not a toast but a redirection
this._blogs.getBlog(id, (error) => {
  if (!hasErrorCode(error, 'blogs.not_found')) return;
  this._router.navigate(['/blogs']);
  return 'handled';
});
```

The error still reaches the subscriber of the request in every case: the handler only replaces the
notification.

### Translation

```typescript
provideTranslation(() => ({
  languages: [
    { code: 'en-US', locale: localeEn },
    { code: 'fr-FR', locale: localeFr },
  ],
  defaultLanguage: injectConfig().defaultLanguage,
  sources: [httpSource(), ...moduleSources()], // the files of the application, then the modules
}));
```

A source is any function `(lang) => MaybeAsync<object>` run in an injection context: an endpoint of
the back, a bundled JSON file through `import()`. The later sources win on the same key.
`TRANSLATION_SERVICE` gives `currentLanguage`, `languages`, `setLanguage(code)` and `instant(key)`;
a template uses the pipe of ngx-translate.

### Replacing a service

```typescript
@Injectable()
class SessionStorageService implements IStorageService { ... }

provideStorage({ service: SessionStorageService });
```

The same goes for `provideTheme({ service })` and `provideTranslation({ service })`: the
implementation of the interface is the only contract.

## Adding to core

- A new subject with its own dependencies or of its own size gets an entry point
  ([libraries](libraries.md#adding-an-entry-point)); a small addition to the base of an application
  goes to the primary entry point.
- Inside a large entry point, one folder per subject under `src/lib` (`auth/src/lib/bff`,
  `modules/src/lib/slots`), with an `index.ts` grouping its exports by folder.
- A helper shared by the specs of an entry point is `src/lib/testing.ts`: never exported, out of the
  coverage and of the JSDoc rule.
