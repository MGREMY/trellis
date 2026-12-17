---
name: Docker
order: 6
---

# Docker

Each host has its image, except the AppHost, which is for development only.

## Build the images

From the root of the application:

```bash
docker build -f docker/migrator/Dockerfile -t migrator .
docker build -f docker/myWiki/Dockerfile -t api .
docker build -f docker/worker/Dockerfile -t worker .
docker build -f docker/gateway/Dockerfile -t gateway .
```

The API and the Gateway listen on port `8080`, in HTTP. The Worker and the Migrator listen to
nothing. The containers do not run as root.

## Order of start

1. The Migrator, alone. It exits with `0` once the database is up to date, with another code on
   error.
2. The API and the Worker, which refuse to start before that.
3. The Gateway.

## Example

The containers run in the `Production` environment: every required
[setting](/trellis/back/application/configuration) must be given. Only the Gateway publishes a port.

```yaml
services:
  migrator:
    image: migrator
    environment:
      Migrator__Database__ConnectionString: 'Host=postgres;Username=app;Password=secret;Database=myWiki'
    depends_on:
      postgres: { condition: service_healthy }

  api:
    image: api
    restart: unless-stopped
    environment:
      Api__Database__ConnectionString: 'Host=postgres;Username=app;Password=secret;Database=myWiki'
      Api__Cache__ConnectionString: 'redis:6379,password=secret'
      Api__Auth__Authority: 'https://auth.example.com/realms/myWiki'
      Api__Auth__Audience: 'myWiki-back'
      Api__ForwardedHeaders__KnownNetworks__0: '172.16.0.0/12'
      Modules__Blogs__Enabled: 'true'
    depends_on:
      migrator: { condition: service_completed_successfully }

  worker:
    image: worker
    restart: unless-stopped
    environment:
      Worker__Database__ConnectionString: 'Host=postgres;Username=app;Password=secret;Database=myWiki'
      Worker__Cache__ConnectionString: 'redis:6379,password=secret'
      Worker__MessageBroker__ConnectionString: 'amqp://app:secret@rabbitmq:5672'
      Modules__Blogs__Enabled: 'true'
    depends_on:
      migrator: { condition: service_completed_successfully }

  gateway:
    image: gateway
    restart: unless-stopped
    ports:
      - '8080:8080'
    environment:
      Gateway__Clusters__back: 'http://api:8080'
      Gateway__Clusters__front: 'http://front:8080'
      Gateway__Cache__ConnectionString: 'redis:6379,password=secret'
      Gateway__Auth__Authority: 'https://auth.example.com/realms/myWiki'
      Gateway__Auth__ClientId: 'myWiki-bff'
      Gateway__Auth__ClientSecret: '<from your secret store>'
      Gateway__Auth__Scopes__0: 'openid'
      Gateway__Auth__Scopes__1: 'profile'
      Gateway__Auth__Scopes__2: 'email'
      Gateway__Auth__Audience: 'myWiki-back'
      Gateway__Session__IdleTimeout: '00:30:00'
      Gateway__ForwardedHeaders__KnownNetworks__0: '10.0.0.0/8'
    depends_on: [api]

  postgres:
    image: postgres:17
    environment: { POSTGRES_USER: app, POSTGRES_PASSWORD: secret, POSTGRES_DB: myWiki }
    volumes: ['postgres:/var/lib/postgresql/data']
    healthcheck:
      test: ['CMD', 'pg_isready', '-h', 'localhost', '-U', 'app']
  redis:
    image: redis:8
    command: redis-server --requirepass secret --appendonly yes
    volumes: ['redis:/data']
  rabbitmq:
    image: rabbitmq:4
    hostname: rabbitmq
    environment: { RABBITMQ_DEFAULT_USER: app, RABBITMQ_DEFAULT_PASS: secret }
    volumes: ['rabbitmq:/var/lib/rabbitmq']

volumes: { postgres: {}, redis: {}, rabbitmq: {} }
```

- The front and Keycloak are not in this example. The front has
  [its own image](/trellis/front/application/docker): [deploy](/trellis/guides/deploy) adds it.
- `KnownNetworks` is the network of the caller: the one of the Gateway for the API, the one of the
  proxy for the Gateway. Use yours.
- Keep the passwords and the client secret in the secret store of your orchestrator.

## The proxy in front of the Gateway

The Gateway speaks plain HTTP: HTTPS ends at the proxy in front of it. The browser must use HTTPS,
since the cookies are `Secure` outside of development. The proxy must:

- send `X-Forwarded-Proto`, and be in `Gateway:ForwardedHeaders:KnownNetworks`. Otherwise the
  Gateway believes it is in HTTP, and the sign-in fails;
- let the WebSockets through, for `/api/notifications/hub`.

With nginx:

```nginx
map $http_upgrade $connection_upgrade { default upgrade; "" close; }   # in the http block

location / {
    proxy_pass http://gateway:8080;
    proxy_http_version 1.1;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header Upgrade $http_upgrade;
    proxy_set_header Connection $connection_upgrade;
}
```

## Keycloak

The realm of the AppHost is for development only. In production, the `myWiki-bff` client needs,
under the public address of the application:

| Setting                 | Value                                                   |
| ----------------------- | ------------------------------------------------------- |
| Redirect URI            | `/signin-oidc`                                          |
| Post-logout URIs        | `/signout-callback-oidc` and `/app/account-unavailable` |
| Back-channel logout URL | `/bff/backchannel`                                      |
| Audience mapper         | adds `myWiki-back` to the access token                  |

The address of the realm (`Authority`) must be in HTTPS.

## Health and instances

- The API and the Gateway answer on `/alive` (the process responds) and `/health`. The `/health` of
  the API also checks PostgreSQL and Redis. The Worker has no health endpoint.
- Every host can run in several instances, except the Migrator. The API and the Worker must share
  the same Redis.
- The sessions are in Redis: several Gateways need no sticky session, and a restart keeps the users
  signed in. If Redis loses its data, everyone signs in again.
