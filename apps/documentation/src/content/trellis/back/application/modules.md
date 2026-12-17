---
name: Native modules
order: 3
---

# Native modules

A generated application comes with three modules that work as they are: `users`, `roles` and
`notifications`. They are ordinary modules of your solution: read them as examples, and change them.

The routes below are the ones of the browser, through the Gateway. All of them need a signed-in
user.

## Users

The people who signed in. A user is created at their first sign-in, from their Keycloak account.

| Route                          | Permission    | Does                                                    |
| ------------------------------ | ------------- | ------------------------------------------------------- |
| `GET /api/users/me`            |               | The current user                                        |
| `QUERY /api/users`             | `users:read`  | A page of users                                         |
| `GET /api/users/search?q=text` | `users:read`  | The users whose name or email contains the text         |
| `GET /api/users/{id}`          | `users:read`  | One user                                                |
| `DELETE /api/users/{id}`       | `users:write` | Deletes a user, who cannot sign in any more             |
| `POST /api/users/sync`         |               | Called by the Gateway at each sign-in: creates the user |

- The row of a deleted user is kept and hidden (soft deletion).
- The last superadmin cannot be deleted.
- The module publishes two messages: `UserCreated` and `UserDeleted`.

## Roles

A role is a set of permissions. A user has the permissions of all their roles.

| Route                                         | Permission    | Does                                             |
| --------------------------------------------- | ------------- | ------------------------------------------------ |
| `GET /api/roles/me/permissions`               |               | The permissions of the current user              |
| `QUERY /api/roles`                            | `roles:read`  | A page of roles                                  |
| `GET /api/roles/search?q=text`                | `roles:read`  | The roles whose name contains the text           |
| `GET /api/roles/{id}`                         | `roles:read`  | One role                                         |
| `GET /api/roles/{id}/permissions`             | `roles:read`  | Every permission, given to the role or not       |
| `POST /api/roles`                             | `roles:write` | Creates a role                                   |
| `PUT /api/roles/{id}`                         | `roles:write` | Renames a role                                   |
| `DELETE /api/roles/{id}`                      | `roles:write` | Deletes a role                                   |
| `PUT /api/roles/{id}/permissions/{key}`       | `roles:write` | Gives a permission to the role, or takes it back |
| `PUT /api/roles/{id}/inclusions/{includedId}` | `roles:write` | Adds the permissions of another role             |
| `PUT /api/roles/{id}/users/{userId}`          | `roles:write` | Gives the role to a user, or takes it back       |

- The last three routes take the body `{ "granted": true }` to give, `{ "granted": false }` to take
  back.
- The Migrator creates the `superadmin` role. It has every permission, and cannot be renamed,
  deleted or given other permissions. The first user to sign in receives it.
- The last superadmin keeps the role: taking it back is refused.

## Notifications

Messages shown to a user: stored, then pushed to the browser while it is connected.

| Route                              | Does                                  |
| ---------------------------------- | ------------------------------------- |
| `GET /api/notifications`           | The last 50 notifications of the user |
| `PUT /api/notifications/{id}/read` | Marks a notification as read          |
| `/api/notifications/hub`           | SignalR hub that pushes the new ones  |

- The module has no permission: each user only sees their own notifications.
- No native module sends any. [Send one](/trellis/back/module/messages) from yours.
- The hub only accepts WebSockets. The browser receives a notification with the method
  `notification`.
- Every night at 3:00 UTC, the Worker deletes the notifications read for more than 90 days.

Two settings of the Worker change that:

```json
{
  "Modules": {
    "Notifications": {
      "Retention": "30.00:00:00",
      "Schedules": { "PurgeNotifications": "0 5 * * *" }
    }
  }
}
```

`Retention` is how long a read notification is kept, here 30 days. The schedule is a cron, in UTC.

## Active modules

The native modules are always active. The hosts declare them with `Core`:

```csharp
builder.AddModules(modules => modules
    .Core<UsersModuleDefinition>(users => users.AddUsers(), endpoints => endpoints.MapUsers())
```

Yours are declared with `Module`, and are active when the configuration says so. In development, it
is in the `appsettings.Development.json` of the API and of the Worker:

```json
{
  "Modules": {
    "Blogs": { "Enabled": true }
  }
}
```

Everywhere else, it is an environment variable, `Modules__Blogs__Enabled=true`: see
[Docker](/trellis/back/application/docker).

- The section is the id of the module in PascalCase: `blog-posts` reads `Modules:BlogPosts`.
- Without `Enabled`, the module is not active: no route, no service, no handler.
- The API and the Worker each read their own configuration: enable a module in both.
- The host refuses to start when an active module requires one that is not.

`GET /api/modules` lists the ids of the active modules. The front reads it to show only those: see
the [front modules](/trellis/front/packages/modules).
