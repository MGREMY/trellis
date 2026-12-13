# Auth

> **Read this when** you touch `@mgremy/core/auth`: the authentication, the BFF client or
> interceptor, the authorization, its requirements and handlers, or the guards.

`@mgremy/core/auth` answers two questions: who the user is (authentication), and what they may do
(authorization). Both are factories of the application ([core](core.md#factories)).

```
auth/src/lib/
├── authentication/   createAuth, IAuthService, AUTH_SERVICE, authenticatedGuard, anonymousGuard
├── authorization/    createAuthorization, requirements, handlers, authorizedGuard
├── bff/              bffClient, bffInterceptor
└── navigation.ts     URL helpers of the guards (internal)
```

## Authentication

`createAuth({ client, parse, service })` returns `provideAuth`, `injectAuth`, `authenticatedGuard`
and `anonymousGuard`, typed by the user (`BffUser` by default).

- The `AuthService` talks to what holds the session through an `AuthClient`: `loadUser()`,
  `login(returnUrl)`, `logout()`. `bffClient()` is the default client.
- `parse` validates or converts the loaded user; an error it throws fails the load. `service`
  replaces the whole service.
- The user is loaded once, before the first render (`whenReady()`, memoized). Having no session is
  not a failure; any other error stops the startup.
- `init()` loads the user again (with a BFF, this also renews the CSRF cookie); `clear()` forgets
  the user without signing out, when the session has expired.
- The user has no roles: what a user may do is the business of the authorization.

## BFF

The browser never holds a token: the session is an HttpOnly cookie of the BFF (the Gateway of the
back), and login and logout are redirections.

- `bffClient({ userUrl, loginUrl })`: `/bff/user` gives the user (401 is anonymous) and its
  `logoutUrl`, `/bff/login?returnUrl=...` starts the login. While the page leaves, the promise never
  settles, so that the router shows nothing else meanwhile.
- The XSRF cookie and header names of Angular are those of the BFF: the application configures
  nothing.
- `bffInterceptor`, placed after `errorInterceptor`, only handles the requests of the own origin:
  - a 401 forgets the user and starts the login, the error still goes to the caller;
  - a 403 with the code `csrf_token_invalid` reloads the user, which renews the cookie, and sends
    the request once more with the new token; a request saved this way is not notified;
  - the request loading the user is left alone: its 401 means anonymous.

## Authorization

`createAuthorization(auth, { permissions, handlers, forbiddenUrl })` returns `provideAuthorization`,
`injectAuthorization` and `authorizedGuard`, typed by the handlers:
`RequirementOf<typeof authorization>` is the requirement type of the application.

A requirement is one of:

| Form                 | Met when                | Example                                          |
| -------------------- | ----------------------- | ------------------------------------------------ |
| object               | every key is met (AND)  | `{ permissions: ['users:read', 'users:write'] }` |
| list of objects      | one of them is met (OR) | `[{ permissions: 'a' }, { permissions: 'b' }]`   |
| function of the user | it returns `true`       | `(user) => user.email === 'jane@example.com'`    |

- Each key is checked by the handler of the same name, which receives the user, the value and the
  context (the loaded permissions). `defaultHandlers` has `permissions`: a list of values needs all
  of them, "any of" is a list of objects. `permissionHandler(select)` builds the same check on a
  list of the user.
- `handlers` replaces `defaultHandlers`: spread it to keep `permissions`. The requirement type only
  accepts the keys of the handlers, with the value each one expects.
- Whatever cannot be checked is denied, with an error in development: an anonymous user, an empty
  object or list, a key without handler or with `undefined`, a handler that throws or returns
  anything but `true`.
- `permissions` loads the permissions of the signed-in user (`/api/roles/me/permissions` in a
  generated application), once per session, before the first render. A late answer goes to the
  session that asked for it: a logout followed by another login starts empty.
- `isAuthorized(requirement)` is reactive: a template or a `computed()` follows the user and their
  permissions.

### How a requirement is checked

`isAuthorized(requirement)` walks the requirement down to the handlers:

1. No signed-in user: denied, whatever the requirement.
2. A function: called with the user; met only when it returns `true`.
3. A list: each object is checked as below, one met is enough. An empty list is denied.
4. An object: each key is checked, all must be met. An empty object is denied. For each key:
   - the handler of the same name is looked up in `handlers`; no handler: denied;
   - a value `undefined`: denied;
   - the handler is called with `(user, value, { permissions })`; met only when it returns `true` (a
     thrown error is denied and logged).

`permissionHandler(select?)`, the handler of `permissions` in `defaultHandlers`, then compares
lists:

1. The owned list is `select(user)` when given, otherwise the permissions loaded by the
   `permissions` option of `createAuthorization` (missing: an empty list). The user itself is not
   read: `BffUser` has no permissions, `defaultHandlers` only uses the loaded list.
2. The value becomes a list: `'users:read'` is `['users:read']`. An empty list is denied.
3. Met when the owned list holds `*`, as on the back, or every required value.

With the permissions `['users:read', 'users:write']` loaded, and a `team` handler checking
`user.teams` (`['ops']`):

| Requirement                                          | Result | Why                                    |
| ---------------------------------------------------- | ------ | -------------------------------------- |
| `{ permissions: 'users:read' }`                      | met    | owned                                  |
| `{ permissions: ['users:read', 'users:delete'] }`    | denied | `users:delete` is missing: AND         |
| `[{ permissions: 'users:delete' }, { team: 'ops' }]` | met    | the second object is met: OR           |
| `{ permissions: 'users:read', team: 'hr' }`          | denied | `team` is not met: every key is needed |
| `{ roles: 'admin' }`                                 | denied | no `roles` handler (logged)            |
| anything, with `['*']` loaded                        | met    | `*` grants every permission            |
| `{}`, `[]`, `{ permissions: [] }`                    | denied | nothing to check (logged)              |

### Where the permissions come from

The `permissions` option is the only source of the `permissions` of the context:

- it is called once per session, after the user is loaded and before the first render, in an
  injection context; never for an anonymous user;
- its result is kept until the session changes (logout, login of someone else); a failure stops the
  startup, like the user;
- without it, the list stays empty: `{ permissions: ... }` is always denied, unless the handler
  reads the user (`permissionHandler((user) => user.permissions)`).

The endpoint of the permissions belongs to the application, not to the packages. It returns the
permissions as the back checks them: `*` included, which grants every permission on both sides
([permissions](../common/modules.md#permissions)).

## Guards

`authenticatedGuard`, `anonymousGuard(options?)` and `authorizedGuard(requirement, options?)` return
guards that take no argument, so they fit `canMatch` (to prefer: the code of the route is not
downloaded) as well as `canActivate`.

- An anonymous user goes to the login, then comes back to the page they asked for.
- A signed-in user lacking a right sees the forbidden page (`forbiddenUrl`, `/forbidden` by default)
  under the URL they asked for (`browserUrl`, not `skipLocationChange`, which would keep the URL of
  the previous page after a click): a reload tries it again.
- `anonymousGuard` sends a signed-in user to `redirectTo` (`/` by default).
- The guards exported by the entry point are untyped, for generic code; an application uses those of
  its factories.

## Recipes

### The defaults (a generated application)

```typescript
// platform.ts
export const auth = createAuth();
export const authorization = createAuthorization(auth, {
  permissions: () => inject(HttpClient).get<string[]>('/api/roles/me/permissions'),
});
export const { provideAuth, injectAuth, authenticatedGuard, anonymousGuard } = auth;
export const { provideAuthorization, injectAuthorization, authorizedGuard } = authorization;
export type AppRequirement = RequirementOf<typeof authorization>;

// app.config.ts
provideHttpClient(withInterceptors([errorInterceptor, bffInterceptor])),
provideAuth(),
provideAuthorization(),

// routes
{ path: 'users', canMatch: [authorizedGuard({ permissions: 'users:read' })], loadChildren: ... }
```

In a component, `isAuthorized` is reactive:

```typescript
private readonly _authorization = injectAuthorization();
protected readonly canDelete = computed(() =>
  this._authorization.isAuthorized({ permissions: 'users:delete' })
);
```

### A typed user

The BFF may return more than `BffUser`: `parse` validates it and gives its type to everything.

```typescript
const UserSchema = BffUserSchema.extend({ teams: z.array(z.string()) });
export const auth = createAuth({ parse: UserSchema.parse }); // Auth<z.output<typeof UserSchema>>
```

### A handler of your own

A handler is a function `(user, value, context) => boolean`; its parameter type is the value the
requirements accept for its key.

```typescript
export const authorization = createAuthorization(auth, {
  permissions: () => ...,
  handlers: {
    ...defaultHandlers, // keeps `permissions`
    team: (user, team: string) => user.teams.includes(team),
    roles: permissionHandler((user) => user.roles), // the same comparison, on a list of the user
  },
});

authorizedGuard({ team: 'ops' }); // typed: { team: 42 } or { teamz: 'ops' } does not compile
```

### Permissions carried by the user

When the user already has its permissions, no request is needed: no `permissions` option, and a
`permissions` handler reading the user.

```typescript
createAuthorization(auth, {
  handlers: { permissions: permissionHandler((user) => user.permissions) },
});
```

### Another session than a BFF

An `AuthClient` talks to whatever holds the session (an OIDC library, a popup...):

```typescript
createAuth({
  client: () => {
    const oidc = inject(OidcClient);
    return {
      loadUser: () => oidc.getUser(), // undefined or null: anonymous
      login: (returnUrl) => oidc.signinRedirect({ state: returnUrl }), // may never settle
      logout: () => oidc.signoutRedirect(),
    };
  },
});
```

`bffInterceptor` is then not used: the application adds its own (a bearer token, for instance). A
`login` that stays on the page (a popup) settles once done, and the user is loaded again.

### Replacing a service

`service` replaces `AuthService` (`createAuth({ service })`), for a behaviour the client cannot
give. The service must implement `IAuthService<TUser>`; `client` and `parse` are then not used. The
authorization has no `service` option: its behaviour is given by its handlers and its `permissions`.

## Pitfalls

- `bffInterceptor` without `provideAuth()` fails at the first request: it injects `AUTH_SERVICE`.
- `provideAuthorization()` needs `provideAuth()`, and a module with a requirement needs
  `provideAuthorization()`: without it, access is denied and an error is logged
  ([modules](modules.md)).
