---
name: Configuration
order: 3
---

# Configuration

The application is built once, and configured when it starts: the same image serves every
environment.

## Where the values come from

| Source                                                      | Holds                                          |
| ----------------------------------------------------------- | ---------------------------------------------- |
| `libs/platform/src/environments/environment.development.ts` | The values of your machine                     |
| `apps/mywiki/public/assets/config.json`                     | The values of the other environments           |
| The variables of the container                              | What fills `config.json` when the image starts |

`config.json` wins over the environment. Its values are placeholders:

```json
{
  "apiUrl": "${APP_API_URL}",
  "defaultLanguage": "${APP_DEFAULT_LANGUAGE}"
}
```

On your machine nothing replaces them: a placeholder is ignored, and the value of the environment
applies. In the image, [a script](/trellis/front/application/docker) replaces them by the variables
of the container. `environment.production.ts` is empty on purpose: a forgotten variable stops the
start instead of running with the wrong value.

| Key               | Variable               | Development | Meaning                                   |
| ----------------- | ---------------------- | ----------- | ----------------------------------------- |
| `apiUrl`          | `APP_API_URL`          | `/api`      | Address of the API, through the Gateway   |
| `defaultLanguage` | `APP_DEFAULT_LANGUAGE` | `en-US`     | Language of a user who has not chosen one |

Both are required. Keep `apiUrl` on the address of the application (`/api`): the session is a cookie
of the Gateway, and a request sent elsewhere does not carry it.

## Read a value

```typescript
import { injectConfig } from '@libs/platform';

private readonly _config = injectConfig();
```

The values are typed and never change while the application runs. Only `config.ts` may import the
environments: `pnpm run lint:deps` refuses the others.

## Add a value

With the address of a support page as an example.

1. Add it to the schema:

> libs/platform/src/lib/config.ts

```typescript
schema: z.object({
  apiUrl: z.string().min(1),
  defaultLanguage: z.string().min(1),
  /** Page opened by the help link */
  supportUrl: z.string().min(1),
}),
```

2. Add it to the three files of `libs/platform/src/environments`: your value in
   `environment.development.ts`, an empty one in the two others.

```typescript
export const environment = {
  apiUrl: '/api',
  defaultLanguage: 'en-US',
  supportUrl: 'https://support.example.com',
};
```

3. Add its placeholder:

> apps/mywiki/public/assets/config.json

```json
{
  "apiUrl": "${APP_API_URL}",
  "defaultLanguage": "${APP_DEFAULT_LANGUAGE}",
  "supportUrl": "${APP_SUPPORT_URL}"
}
```

4. Give `APP_SUPPORT_URL` to the container. The image does not change.

For a value that may be missing, write `z.string()`, without `min(1)`: it is then empty. Never put a
secret here: the browser downloads this file.

`libs/platform` is shared by the applications of the workspace: they all have the same keys, each
with its own `config.json`.

## Styles

> apps/mywiki/src/styles/styles.css

```css
@import 'tailwindcss';
@import '@mgremy/styles';

/* The theme chosen by the user, set on <html> by the ThemeService */
@custom-variant dark (&:where(.dark, .dark *));
```

- Tailwind works in every template of the workspace, with its `dark:` variant.
- The colors of the components come from `@mgremy/styles`: see
  [theming](/ng-primitives/styles/theming).
- The font is `apps/mywiki/src/fonts/roboto.ttf`. To change it, replace the `@font-face` and
  `--default-font-family`, in the same file.

## Build settings

They are in `apps/mywiki/project.json`:

- `baseHref` is `/app/`, the path the Gateway gives to the front. It is part of the build, not of
  the configuration.
- The build warns when the first download goes over 1024 kB, and fails over 1.5 MB, before
  compression.
