---
name: Add a module
order: 2
---

# Add a module

The whole way, from the table to the page, with the module `blogs` of the application `MyWiki`. Each
step links to the page that details it.

Start with the back: the front follows its routes, its permissions and its codes.

## On the back

1. **Generate it**, then [declare and activate it](/trellis/back/module/create) in the API and in
   the Worker.

   ```bash
   dotnet new mgremy-module -n Blogs --app MyWiki
   ```

2. **Store the data**: [an entity and a migration](/trellis/back/module/data).
3. **Write the use cases**: [the services and their errors](/trellis/back/module/services).
4. **Open the routes**: [the endpoints](/trellis/back/module/endpoints), with their validation, the
   paginated list and the search.
5. **Protect them**: [the permissions](/trellis/back/module/permissions).
6. **Do the rest later**, if needed:
   [messages, notifications and scheduled tasks](/trellis/back/module/messages).

Check the routes in Scalar, `http://localhost:5299/api/scalar`, before you start the front.

## On the front

1. **Generate it**, with [the same id](/trellis/front/module/create).

   ```bash
   pnpm exec nx g @mgremy/plugin:module blogs --app mywiki
   ```

2. **Call the API**: [the model and the calls](/trellis/front/module/data).
3. **Show it**: [the list, the detail and the form](/trellis/front/module/pages).
4. **Explain what fails**: [the errors](/trellis/front/module/errors).
5. **Hide what is not allowed**: [the permissions](/trellis/front/module/permissions).
6. **Make it easy to find**: [the navigation and the search](/trellis/front/module/navigation).
7. **Write the texts**: [the translations](/trellis/front/module/translations).
8. **Describe its notifications**, if it sends some:
   [the notifications](/trellis/front/module/notifications).

## What must match

Nothing is generated from one side to the other: these names are written twice.

| What                | On the back                | On the front                                | Example             |
| ------------------- | -------------------------- | ------------------------------------------- | ------------------- |
| Id of the module    | `BlogsModule.Id`           | `id` of the descriptor                      | `blogs`             |
| Permissions         | `BlogsPermissions`         | `BlogsPermissions`                          | `blogs:write`       |
| Error codes         | `BlogsErrors`              | `BlogsErrors`, and the texts under `errors` | `blogs.title_taken` |
| Routes              | `MapBlogs()`               | `BlogsApi`, after `apiUrl`                  | `/blogs/{id}`       |
| Requests, responses | the records of `Endpoints` | the types and schemas of `model`            | `title`, `version`  |
| Notification types  | `type` of the notification | `BlogsNotificationTypes`                    | `blog-created`      |

When a name differs:

- the id: the module is a 404 page on the front, with a warning in the console;
- a permission: the button or the page stays hidden, even for someone who has the right one. The
  superadmin, who has them all, does not see the problem;
- an error code: the user gets a general message instead of yours;
- a response: the schema refuses it, and the page shows an error;
- a notification type: the notification is not shown.

## See it

Restart the back, reload the front. The module appears when the three are true:

1. it is active: `GET /api/modules` lists `blogs`;
2. the user has `blogs:read`, through a role;
3. it is declared in `app.config.ts`, and has an entry in the navigation.
