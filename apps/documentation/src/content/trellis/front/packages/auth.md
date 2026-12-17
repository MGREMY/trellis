---
name: Auth
order: 1
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/auth'
---

# Auth

**createAuth()**, in **@mgremy/core/auth**, creates the authentication of the application, typed by
its user. The default client works with a **BFF** (Backend For Frontend): the session lives in an
HttpOnly cookie managed by the BFF, the browser never holds a token. An app initializer loads the
session's user before the first render: the application does not start when it cannot be loaded,
whereas having no session is not a failure.

## Configuration

> platform.ts

```typescript
export const auth = createAuth();
export const { provideAuth, injectAuth, authenticatedGuard, anonymousGuard } = auth;
```

> app.config.ts

```typescript
export const appConfig: ApplicationConfig = {
  providers: [
    provideHttpClient(withInterceptors([errorInterceptor, bffInterceptor])),
    provideAuth(),
  ],
};
```

The names of the anti-forgery header and cookie of Angular are those of the BFF: do not add
**withXsrfConfiguration()**.

### Options

|  name   |          type           |    default value     |
| :-----: | :---------------------: | :------------------: |
| client  |   `() => AuthClient`    |    `bffClient()`     |
|  parse  | `(user: unknown) => T`  |                      |
| service | `Type<IAuthService<T>>` | the built-in service |

- **client** creates, in an injection context, what holds the session. **bffClient()** reads the
  user from **/bff/user** (**401** is an anonymous user, any other failure stops the startup) and
  signs in through **/bff/login**: both can be changed with **userUrl** and **loginUrl**.
- **parse** validates or converts the user, which is a **BffUser** by default (`sub`, `name`,
  `email` and `logoutUrl`). The user keeps the extra fields sent by the BFF, so that **parse** can
  read them. An error it throws fails the load.
- **service** replaces the whole service: **client** and **parse** are then not used.

### bffInterceptor

Placed after **errorInterceptor**, it sends a **401** of the own origin of the application to the
login, and sends once more a request refused for its CSRF token, with a renewed one.

## Usage

```typescript
const auth = injectAuth();

auth.isAuthenticated(); // Signal<boolean>
auth.user(); // Signal<User | undefined>
auth.login('/dashboard'); // back to /dashboard after the login, current page by default
auth.logout(); // follows the logoutUrl given by the BFF
auth.init(); // loads the user again
auth.whenReady(); // waits for the first load of the user
auth.clear(); // forgets the user without signing them out
```

Generic code, which does not know the type of the user, injects **AUTH_SERVICE** instead.

The user has no roles: see [Authorization](/trellis/front/packages/authorization) to know what a
user may do.

## Guards

**authenticatedGuard** and the guard created by **anonymousGuard()** fit **canMatch**, which runs
before the code of the route is downloaded, and **canActivate**.

```typescript
export default [
  { path: 'account', canMatch: [authenticatedGuard], loadChildren: () => import('./account') },
  { path: 'welcome', canMatch: [anonymousGuard({ redirectTo: '/dashboard' })], component: Welcome },
] as Routes;
```

- **authenticatedGuard**: an anonymous user goes to **login()**, back to the requested page
  afterwards.
- **anonymousGuard**: a signed-in user goes to **redirectTo** (**/** by default).
