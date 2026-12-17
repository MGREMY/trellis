---
name: Deploy
order: 3
---

# Deploy

In production, the application is five images and four services around them. Nothing is specific to
a hosting provider: any place that runs containers is enough.

## What runs

| Image      | Built from                                     | Seen by                         |
| ---------- | ---------------------------------------------- | ------------------------------- |
| `gateway`  | the back                                       | the browser, through your proxy |
| `api`      | the back                                       | the Gateway                     |
| `worker`   | the back                                       | nobody                          |
| `migrator` | the back                                       | nobody: runs once, then exits   |
| `front`    | [the front](/trellis/front/application/docker) | the Gateway                     |

The commands that build the images of the back are in
[its Docker page](/trellis/back/application/docker), with a full example for Docker Compose.

You also need:

- PostgreSQL, Redis and RabbitMQ;
- Keycloak, with a realm of your own: the one of the AppHost is for development only;
- a proxy with HTTPS in front of the Gateway.

## Add the front to the back

The Compose example of the back already gives the address `http://front:8080` to the Gateway. Add
the service:

```yaml
front:
  image: front
  restart: unless-stopped
  environment:
    APP_API_URL: '/api'
    APP_DEFAULT_LANGUAGE: 'en-US'
```

Only the Gateway publishes a port. The front, the API and the Worker stay on the private network.

## The settings that join them

| Setting                                                           | On           | Must be                                            |
| ----------------------------------------------------------------- | ------------ | -------------------------------------------------- |
| `Gateway__Clusters__front`                                        | Gateway      | the address of the front                           |
| `Gateway__Clusters__back`                                         | Gateway      | the address of the API                             |
| `APP_API_URL`                                                     | front        | `/api`, since the browser goes through the Gateway |
| `Api__Auth__Authority`, `Gateway__Auth__Authority`                | API, Gateway | the same realm, in HTTPS                           |
| `Api__Auth__Audience`, `Gateway__Auth__Audience`                  | API, Gateway | the same audience                                  |
| `Api__Cache__ConnectionString`, `Worker__Cache__ConnectionString` | API, Worker  | the same Redis                                     |
| `Modules__Blogs__Enabled`                                         | API, Worker  | the same value, for each of your modules           |
| `...__ForwardedHeaders__KnownNetworks__0`                         | API, Gateway | the network of what calls them                     |

The [configuration](/trellis/back/application/configuration) lists every setting. A host that misses
a required one refuses to start, and says which.

## The order

1. The Migrator, alone. It must exit with `0`.
2. The API and the Worker. They refuse to start on a database that is not up to date.
3. The front and the Gateway.

Follow the same order for a new version.

## Keycloak and the proxy

Both are in the [Docker page of the back](/trellis/back/application/docker): the addresses to
declare in the client of Keycloak, and an nginx example. Two things are easy to forget:

- the proxy must send `X-Forwarded-Proto`, or the sign-in fails;
- it must let the WebSockets through, or the notifications only appear after a reload.

## Check it

1. `/health` answers on the Gateway and on the API.
2. `/app` opens the sign-in page, then the application.
3. The first user to sign in becomes superadmin: sign in yourself before you give the address to
   anyone.
