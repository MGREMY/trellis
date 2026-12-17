---
name: Permissions
order: 5
---

# Permissions

A permission is a text, `<module>:<action>`. The module declares it, an endpoint requires it, a role
gives it to users.

## Declare

A generated module has two permissions, `blogs:read` and `blogs:write`. This adds a third one:

> MyWiki.Modules.Blogs.Contracts/BlogsPermissions.cs

```csharp
namespace MyWiki.Modules.Blogs.Contracts;

public static class BlogsPermissions
{
    public const string Read = $"{BlogsModule.Id}:read";
    public const string Write = $"{BlogsModule.Id}:write";
    public const string Delete = $"{BlogsModule.Id}:delete";

    public static readonly IReadOnlyList<string> All = [Read, Write, Delete];
}
```

Add it to `All` too: this is the list that `BlogsModuleDefinition` gives to the application.

There is no migration to write: the permissions of the application are the ones of its active
modules.

## Require

```csharp
api.MapDelete("{id:guid}", V1.DeleteById)
    .Produces(StatusCodes.Status204NoContent)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .RequirePermission(BlogsPermissions.Delete);
```

| Caller                            | Answer |
| --------------------------------- | ------ |
| not signed in                     | 401    |
| signed in, without the permission | 403    |
| signed in, with the permission    | runs   |

The API refuses to start when an endpoint requires a permission that no active module declares.

## Give it to a role

The superadmins have every permission, the new ones included. For the others, a user who has
`roles:write` gives it to a role:

```http
PUT /api/roles/{id}/permissions/blogs:delete

{ "granted": true }
```

then the role to a user:

```http
PUT /api/roles/{id}/users/{userId}

{ "granted": true }
```

`"granted": false` takes it back. The other routes are in
[native modules](/trellis/back/application/modules).

When a module is no longer active, its permissions are not given any more. The roles keep them for
the day it is active again.

## What the front receives

`GET /api/roles/me/permissions` gives the permissions of the current user, as a list:

```json
["blogs:read", "blogs:write"]
```

A superadmin receives the full list. The front uses it to hide what the user cannot do: see
[authorization](/trellis/front/packages/authorization). Hiding is only a comfort: the API checks
each request.
