---
name: Config
order: 3
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/src/lib/config'
---

# Config

**createConfig()** creates the configuration of the application: one schema, shared by the
build-time environment and the runtime file **assets/config.json**. The library imposes no key.

> The base href is not part of the configuration: it comes from `<base href>`, set at build time.

## Configuration

> platform.ts

```typescript
export const { loadConfig, provideConfig, injectConfig } = createConfig({
  schema: z.object({ apiUrl: z.string(), defaultLanguage: z.string() }),
  environment: { apiUrl: '/api', defaultLanguage: 'fr-FR' },
});
```

The environment can come from the files replaced at build time (**environment.ts**,
**environment.production.ts**): it has the keys of the schema.

> main.ts

```typescript
loadConfig()
  .then((config) =>
    bootstrapApplication(App, {
      ...appConfig,
      providers: [...appConfig.providers, provideConfig(config)],
    })
  )
  .catch((err: unknown) => {
    console.error(err);
    // Nothing can be rendered without configuration: show a minimal message
    document.body.textContent = 'The application could not be started. Please try again later.';
  });
```

**loadConfig()** fetches **assets/config.json** (another URL can be given) and merges it over the
environment, nested objects included: a value that is empty or still holds a placeholder (`${...}`)
is ignored and the environment value applies. The result is validated once with the schema, and
frozen. It fails when the file cannot be loaded or does not match.

## Usage

```typescript
const { apiUrl } = injectConfig();
```

`injectConfig()` runs in an injection context, such as the function given to
[provideTranslation](/trellis/front/packages/translation).

## Runtime configuration

> assets/config.json

```json
{
  "apiUrl": "${APP_API_URL}",
  "defaultLanguage": "${APP_DEFAULT_LANGUAGE}"
}
```

In a Docker image based on **nginx**, a script placed in **/docker-entrypoint.d** replaces every
placeholder with the container's environment variables before nginx starts:

> runtime-config.sh

```sh
#!/bin/sh
set -eu

CONFIG=/usr/share/nginx/html/assets/config.json

envsubst < "$CONFIG" > "$CONFIG.tmp"
mv "$CONFIG.tmp" "$CONFIG"
```
