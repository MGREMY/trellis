---
name: Overview
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core'
---

# Core

**@mgremy/core** is a set of factories, guards, services, pipes, resolvers, validators and utilities
for Angular applications.

## Installation

```bash
pnpm add @mgremy/core
```

## Entry points

| Entry point                                                 | Content                                                                                   |
| ----------------------------------------------------------- | ----------------------------------------------------------------------------------------- |
| [@mgremy/core](/documentation/core/config)                  | `createConfig`, `createErrorHandling`, `errorInterceptor`                                 |
| [@mgremy/core/auth](/documentation/core/auth)               | `createAuth`, `createAuthorization`, guards, `bffClient`, `bffInterceptor`                |
| [@mgremy/core](/documentation/core/services)                | Services: storage, theme                                                                  |
| [@mgremy/core/translation](/documentation/core/translation) | `provideTranslation`, `httpSource`                                                        |
| [@mgremy/core/modules](/documentation/core/modules)         | `provideAppModules`, `moduleRoutes`, navigation, breadcrumb, slots, notifications, search |
| [@mgremy/core/models](/documentation/core/models)           | Zod schemas of the contracts of the platform                                              |
| [@mgremy/core/pipes](/documentation/core/pipes)             | `arrayFilter`, `localizedDate`, `enumKeyValuePair`, `firstLetterUpper`                    |
| [@mgremy/core/resolvers](/documentation/core/resolvers)     | `paramResolver`                                                                           |
| [@mgremy/core/validators](/documentation/core/validators)   | `controlMatchValidator`                                                                   |
| [@mgremy/core/utils](/documentation/core/utils)             | `MaybeAsync`, `toPromise`, `hasProperty`, `toURLSearchParams`, `zParse`                   |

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

An application generated with [@mgremy/plugin](/documentation/plugin/generator) comes with this file
and the matching **app.config.ts**.
