---
name: Storage
order: 9
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/src/lib/services/storage.ts'
---

# Storage

**STORAGE_SERVICE** is an **InjectionToken**, providing a way to store user or application data, and
to retrieve it.

## Configuration

In order to configure **STORAGE_SERVICE**, you need to call **provideStorage()**.

> The default implementation uses **localStorage** provided by the browser.

```typescript
export const appConfig: ApplicationConfig = {
  providers: [provideStorage()],
};
```

You can give it a custom **IStorageService** implementation:

```typescript
provideStorage({ service: MyStorageService });
```

## Usage

```typescript
const storageService = inject(STORAGE_SERVICE);

storageService.setItem('key', 'value');
storageService.getItem('key'); // 'value', undefined when there is none
storageService.removeItem('key');
storageService.clear(); // removes every stored value
```
