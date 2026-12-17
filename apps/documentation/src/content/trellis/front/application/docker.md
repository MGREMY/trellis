---
name: Docker
order: 6
---

# Docker

The generator adds an image for the application, in `docker/mywiki`. nginx serves the files; there
is no Node.js in it.

## Build and run

From the root of the workspace:

```bash
docker build -f docker/mywiki/Dockerfile -t front .
```

```bash
docker run -p 4200:8080 -e APP_API_URL=/api -e APP_DEFAULT_LANGUAGE=en-US front
```

The container listens on port `8080`, in HTTP, and does not run as root. Published on port `4200`,
it takes the place of the development server: open it through the Gateway of your machine, at
`http://localhost:5299/app`.

## Variables

| Variable               | Required | Meaning                                                 |
| ---------------------- | -------- | ------------------------------------------------------- |
| `APP_API_URL`          | yes      | Address of the API, `/api` behind the Gateway           |
| `APP_DEFAULT_LANGUAGE` | yes      | Language of a user who has not chosen one, like `en-US` |

When the container starts, `runtime-config.sh` replaces each `${...}` of `assets/config.json` by the
variable with the same name. A missing variable gives an empty value, and the page shows "The
application could not be started". [Adding a value](/trellis/front/application/configuration)
changes `config.json`, never the script.

## Behind the Gateway

The application lives under `/app/`. nginx answers `404` to everything else, and redirects `/app` to
`/app/`.

The browser never calls this container: it only knows the Gateway, which sends it `/app`. Give its
address to the Gateway, and publish no port:

```yaml
front:
  image: front
  restart: unless-stopped
  environment:
    APP_API_URL: '/api'
    APP_DEFAULT_LANGUAGE: 'en-US'

gateway:
  environment:
    Gateway__Clusters__front: 'http://front:8080'
```

The whole example, with the back, is in [deploy](/trellis/guides/deploy).

## Cache and headers

| Files                                            | Cache                                   |
| ------------------------------------------------ | --------------------------------------- |
| Those with a hash in their name, and `media/`    | One year: a new build has other names   |
| `index.html`, `config.json`, the translations... | Checked with the server at each request |

A new version is therefore seen as soon as the page is reloaded.

Every answer has the headers of `security-headers.conf`: `X-Content-Type-Options`, `X-Frame-Options`
(the application cannot be shown in a frame), `Referrer-Policy` and `Permissions-Policy`. The last
one blocks the camera, the microphone and the position: change it if a page needs them.

## Publish the image

With the `github` pipeline, the workspace also has `.github/workflows/mywiki-docker-image.yml`. It
runs when a release is published on GitHub, and pushes the image to the GitHub registry, for `amd64`
and `arm64`:

```text
ghcr.io/<owner>/<repository>/mywiki
```

The release `v1.2.3` gives the tags `1.2.3`, `1.2`, `v1.2.3` and `latest`. A prerelease does not
move `latest`. No secret is needed.
