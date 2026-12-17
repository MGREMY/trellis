---
name: Authorization
order: 2
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/auth'
---

# Authorization

**createAuthorization()**, in **@mgremy/core/auth**, creates the authorization of the application,
on top of its [authentication](/trellis/front/packages/auth). It decides whether the user meets a
**requirement**, in a guard or in a template.

## Configuration

> platform.ts

```typescript
export const authorization = createAuthorization(auth, {
  permissions: () => inject(HttpClient).get<string[]>('/api/roles/me/permissions'),
});
export const { provideAuthorization, injectAuthorization, authorizedGuard } = authorization;
export type AppRequirement = RequirementOf<typeof authorization>;
```

`provideAuthorization()` goes in **app.config.ts**, after **provideAuth()**.

### Options

|     name     |                  type                   |   default value   |
| :----------: | :-------------------------------------: | :---------------: |
| permissions  |  `() => MaybeAsync<readonly string[]>`  |                   |
|   handlers   | `AuthorizationHandlers<TUser, TValues>` | `defaultHandlers` |
| forbiddenUrl |                `string`                 |   `/forbidden`    |

- **permissions** loads the permissions of the user, in an injection context, once the user is
  loaded and only when signed in. The application does not start when it fails.
- **handlers** are the checks, by key of the requirements. They replace **defaultHandlers**
  (**permissions**): spread it to keep it.
- **forbiddenUrl** is shown to a signed-in user lacking a right, without changing the URL.

## Requirements

A requirement is an object whose keys must all be met, a list of objects of which one must be met,
or a function of the user. A list of values given to a key needs all of them: for any of them, use a
list of objects.

```typescript
{ permissions: ['users:read', 'users:write'] }
[{ permissions: 'users:write' }, { team: 'ops' }]
[{ permissions: 'users:read' }, { permissions: 'users:write' }]
(user) => user.email === 'jane@example.com'
```

Everything not clearly allowed is denied: an anonymous user, a key without handler, an empty
requirement or list, a handler that throws. The keys of a requirement are those of the handlers,
checked by the compiler.

### Handlers

A handler receives the user, the value of its key and a context (the loaded `permissions`).
**permissionHandler(select?)** checks a list of strings, the loaded permissions by default. A user
whose list holds `*` has every value.

```typescript
createAuthorization(auth, {
  handlers: {
    ...defaultHandlers,
    roles: permissionHandler((user) => user.roles),
    team: (user, team: string) => user.teams.includes(team),
  },
});
```

## Usage

```typescript
const authorization = injectAuthorization();

authorization.isAuthorized({ permissions: 'users:write' }); // reactive in a template or a computed
authorization.permissions(); // Signal<readonly string[]>, empty when anonymous
```

Generic code, which does not know the requirements, injects **AUTHORIZATION_SERVICE** instead.

```typescript
{ path: 'users', canMatch: [authorizedGuard({ permissions: 'users:read' })], component: Users }
```

**authorizedGuard** sends an anonymous user to the login, then checks again. A signed-in user
lacking the right goes to **forbiddenUrl**, or to the **redirectTo** option of the guard.
