---
name: Introduction
---

# Trellis

Trellis gives you a .NET back and an Angular front that already work together: the sign-in, the
users, the roles, the notifications, and a place for each feature you add. Both are generated in
your repository, and the code is yours.

## What is in it

| Piece                                           | What it gives                                                |
| ----------------------------------------------- | ------------------------------------------------------------ |
| [The back](/trellis/back/application/create)    | A `dotnet new` template: gateway, API, worker and migrator   |
| [The front](/trellis/front/application/create)  | An Nx plugin: the workspace, the application and its image   |
| [The .NET packages](/trellis/back/packages)     | **MGremy.\***: modules, cache, files, schedules, messages    |
| [The Angular packages](/trellis/front/packages) | **@mgremy/core**: session, permissions, errors, translations |
| [The components](/ng-primitives)                | **@mgremy/ng-primitives**: styled and accessible directives  |

The packages hold what every application needs. They are released together, with one version. They
also work without the templates: the components, for example, fit in any Angular application.

## Everything is a module

A feature is a module: `blogs` has its tables, its routes, its permissions and its pages. It has the
same id on the back and on the front, and everything it owns starts with this id.

- The back decides which modules are active. The front asks for them when it starts, and hides the
  others.
- A module only sees what another one agrees to show: its contracts on the back, its `model` on the
  front.
- `users`, `roles` and `notifications` are generated with the application, and always active on the
  back.

It is one application and one database, not microservices.

## How it runs

```text
Browser
   │  session cookie
   ▼
Gateway ──── /app ───► Front         nginx and the Angular files
   │  │
   │  └───── /bff      sign-in with Keycloak, session in Redis
   │
   └──────── /api ───► API ────────► PostgreSQL, Redis
                                        ▲
                       Worker ──────────┘
                         │
                         └─────────► RabbitMQ
```

- The browser only knows the **Gateway**. It never holds a token, only a session cookie.
- The **API** answers the requests. What can wait is saved as a message, with the data.
- The **Worker** sends these messages through RabbitMQ, handles them, and runs the scheduled tasks.
- The **Migrator**, not shown here, updates the database before the others start.

## What is already chosen

The templates are opinionated. They come with:

- PostgreSQL, Redis and RabbitMQ;
- a sign-in through OpenID Connect, with Keycloak in development;
- a front behind the Gateway, under `/app/`: no token in the browser, and no CORS;
- an API that answers codes, never texts: the front translates them;
- Tailwind for the styles, and signals in the Angular code.

The code is in your repository, so you can change any of it. The modules do not know the engines:
the hosts choose them, in their `Program.cs`.

## What you need

| For the back | For the front                       |
| ------------ | ----------------------------------- |
| .NET SDK 11  | Node.js 22.22 or later, 24.15 or 26 |
| Docker       | pnpm                                |

## Where to start

1. [Run the back and the front together](/trellis/guides/run-together).
2. [Add a module](/trellis/guides/add-a-module), from the table to the page.
3. [Deploy](/trellis/guides/deploy).

## For the AI agents

This documentation also exists as plain Markdown. Download the files of the side you work on, or
give their address to your agent:

| Side  | List of the pages                                                                | All the pages in one file                                                                       | Address                                         |
| ----- | -------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------- | ----------------------------------------------- |
| Back  | <a href="/trellis/back/llms.txt" download="trellis-back-llms.txt">llms.txt</a>   | <a href="/trellis/back/llms-full.txt" download="trellis-back-llms-full.txt">llms-full.txt</a>   | `https://doc.mgremy.xyz/trellis/back/llms.txt`  |
| Front | <a href="/trellis/front/llms.txt" download="trellis-front-llms.txt">llms.txt</a> | <a href="/trellis/front/llms-full.txt" download="trellis-front-llms-full.txt">llms-full.txt</a> | `https://doc.mgremy.xyz/trellis/front/llms.txt` |
