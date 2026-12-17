---
name: Overview
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core'
---

# Core

**@mgremy/core** is a set of factories, guards, services, pipes, resolvers, validators and utilities
for Angular applications. The components have [their own documentation](/ng-primitives).

## Installation

```bash
pnpm add @mgremy/core zod
```

**zod** is a peer dependency: your schemas are written with it. **@ngx-translate/core** is only
needed by [@mgremy/core/translation](/trellis/front/packages/translation).

## Entry points

| Entry point                                                     | Content                                                                                   |
| --------------------------------------------------------------- | ----------------------------------------------------------------------------------------- |
| [@mgremy/core](/trellis/front/packages/config)                  | `createConfig`, `createErrorHandling`, `errorInterceptor`, `onApiError`, `hasErrorCode`   |
| [@mgremy/core/auth](/trellis/front/packages/auth)               | `createAuth`, `createAuthorization`, guards, `bffClient`, `bffInterceptor`                |
| [@mgremy/core](/trellis/front/packages#services)                | Services: storage, theme                                                                  |
| [@mgremy/core/translation](/trellis/front/packages/translation) | `provideTranslation`, `httpSource`                                                        |
| [@mgremy/core/modules](/trellis/front/packages/modules)         | `provideAppModules`, `moduleRoutes`, navigation, breadcrumb, slots, notifications, search |
| [@mgremy/core/models](/trellis/front/packages/models)           | Zod schemas of the contracts of the platform, `PlatformErrors`, `isoDate`, `defineSlot`   |
| [@mgremy/core/pipes](/trellis/front/packages/pipes)             | `arrayFilter`, `localizedDate`, `enumKeyValuePair`, `firstLetterUpper`                    |
| [@mgremy/core/resolvers](/trellis/front/packages/resolvers)     | `queryParamResolver`                                                                      |
| [@mgremy/core/validators](/trellis/front/packages/validators)   | `controlMatchValidator`                                                                   |
| [@mgremy/core/utils](/trellis/front/packages/utils)             | `MaybeAsync`, `toPromise`, `hasProperty`, `zParse`                                        |
| @mgremy/core/types                                              | `FormType`: the typed form (`FormGroup`, `FormArray`, `FormControl`) of an object type    |

The authentication, the authorization, the configuration and the error handling are not services you
inject: you create them once, with their types, by calling a factory. It returns the functions to
provide and to inject them.

```typescript
// platform.ts
export const { loadConfig, provideConfig, injectConfig } = createConfig({ schema, environment });
export const auth = createAuth();
export const { provideAuth, injectAuth, authenticatedGuard } = auth;
export const { provideErrorHandling } = createErrorHandling({ parse, notify });
```

## Services

The [storage](/trellis/front/packages/storage) and the [theme](/trellis/front/packages/theme) are
services: each one is an **InjectionToken** with a default implementation, registered by its
provider function in **app.config.ts**, which can also take your own implementation (its `service`
option).

```typescript
export const appConfig: ApplicationConfig = {
  providers: [provideStorage(), provideTheme()],
};
```

## In a generated application

An application generated with [@mgremy/plugin](/trellis/front/application/create) comes with them in
`libs/platform`, one file per concern, and with **providePlatform()**, which provides them all but
the configuration, given by **main.ts**.

## For the AI agents

The documentation of the front, with this library and the components, as plain Markdown to download:

- <a href="/trellis/front/llms.txt" download="trellis-front-llms.txt">llms.txt</a>: the list of the
  pages;
- <a href="/trellis/front/llms-full.txt" download="trellis-front-llms-full.txt">llms-full.txt</a>:
  all the pages in one file.
