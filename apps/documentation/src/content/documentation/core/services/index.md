---
name: Overview
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/src/lib/services'
---

# Services

**@mgremy/core** provides two services: the storage and the theme. Each one is an **InjectionToken**
with a default implementation, registered by its `provide*Config()` function in **app.config.ts**,
which can also take your own implementation.

```typescript
export const appConfig: ApplicationConfig = {
  providers: [provideStorageConfig(), provideThemeConfig()],
};
```

- [STORAGE_SERVICE](/documentation/core/services/storage)
- [THEME_SERVICE](/documentation/core/services/theme)

The [authentication](/documentation/core/auth), the
[authorization](/documentation/core/authorization), the [configuration](/documentation/core/config),
the [error handling](/documentation/core/errors) and the
[translations](/documentation/core/translation) are created by the application.
