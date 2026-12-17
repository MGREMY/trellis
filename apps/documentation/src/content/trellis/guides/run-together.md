---
name: Run the back and the front
order: 1
---

# Run the back and the front

From nothing to the two applications on your machine. The back and the front are two repositories,
or two folders: neither one needs the files of the other.

## 1. Create and start the back

```bash
dotnet new install MGremy.Templates
dotnet new mgremy-app -n MyWiki
```

```bash
cd MyWiki
dotnet build MyWiki.slnx
dotnet run --project Src/AppHost
```

Docker must be running. The first start downloads the images of PostgreSQL, Redis, RabbitMQ and
Keycloak. The prerequisites and the ports are in
[create the back](/trellis/back/application/create).

## 2. Create and start the front

In another terminal, outside of the folder of the back:

```bash
npx create-nx-workspace mywiki-front --preset=@mgremy/plugin --packageManager=pnpm
```

```bash
cd mywiki-front
pnpm exec nx g @mgremy/plugin:app mywiki
pnpm exec nx serve mywiki
```

The options are in [create the front](/trellis/front/application/create).

## 3. Open it

Open `http://localhost:5299/app`, the address of the **Gateway**. For this first sign-in, use the
account `admin`, password `password`.

**The first user to sign in becomes superadmin**, a few seconds later, whatever the account: with
`admin`, the name matches the role. The front only reads the permissions when it starts: reload the
page, and the users and the roles appear in the navigation.

The other account, `user`, has the same password. It has no permission until you give it a role.

## What joins them

| Setting                                      | Where                                                     | Value                   |
| -------------------------------------------- | --------------------------------------------------------- | ----------------------- |
| Address of the front, as the Gateway sees it | `FrontAddress`, in `Src/AppHost/AppHostConstant.cs`       | `http://localhost:4200` |
| Address of the API, as the browser sees it   | `apiUrl`, in `environment.development.ts` of the platform | `/api`                  |
| Path of the front                            | `baseHref`, in `apps/mywiki/project.json`                 | `/app/`                 |

They already match. If you serve the front on another port, change `FrontAddress`. When the Gateway
runs without the AppHost, change `Gateway:Clusters:front` in its `appsettings.Development.json`
instead.

## When it does not work

| What you see                                  | Why                                                                                               |
| --------------------------------------------- | ------------------------------------------------------------------------------------------------- |
| Nothing works on `http://localhost:4200/app/` | The front is alone there: the session and the API are behind the Gateway. Open the port `5299`    |
| An error of the Gateway on `/app`             | The front is not started: the AppHost does not start it                                           |
| "The application could not be started"        | The configuration of the front is wrong, or the API does not answer. The reason is in the console |
| "Account unavailable" after the sign-in       | The account was deleted in the application, or the API did not answer                             |
| No entry in the navigation                    | The user has no permission. Reload after the first sign-in; the next users need a role            |
| A module is missing                           | It is not [active on the back](/trellis/back/module/create), or not declared in `app.config.ts`   |

## Next

[Add a module](/trellis/guides/add-a-module).
