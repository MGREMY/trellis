---
name: Resolvers
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/resolvers'
---

# Resolvers

**@mgremy/core/resolvers** bundles reusable resolvers which you can use in route definitions.

## queryParamResolver

**queryParamResolver** reads a query parameter and gives it to the component, with a default value
when it is missing or empty. The input of the component can then be required, whether the component
is used in a template or by a route.

The type of the default value (a string, a number or a boolean) is the one of the result: the query
parameter is converted to it. A value that is not a number gives the default one, and only `true` is
a **true** boolean.

## Usage

```typescript
export default [
  {
    path: '',
    component: UserListPage,
    resolve: {
      ...queryParamResolver('pageNumber', 1),
      ...queryParamResolver('pageSize', 15),
    },
    runGuardsAndResolvers: 'paramsOrQueryParamsChange',
  },
] as Routes;
```

```typescript
export class UserListPage {
  // ...
  readonly pageNumber = model.required<number>();
  readonly pageSize = model.required<number>();
  // ...
}
```

> The inputs of a routed component are bound by
> `provideRouter(routes, withComponentInputBinding())`. By default, the router does not run the
> resolvers again when only a query parameter changes, hence **runGuardsAndResolvers**.
