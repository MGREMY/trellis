# Documentation site

> **Read this when** you work on the documentation site (`apps/documentation`): a page, the layout,
> a playground, an example, or the metadata generator.

## Structure

The site is an [AnalogJS](https://analogjs.org) application, prerendered as static pages. Every
Markdown file of `src/content/` is a route, rendered inside the layout of its section:

| Route                       | Layout                        | Content                                                                   |
| --------------------------- | ----------------------------- | ------------------------------------------------------------------------- |
| `/`                         | `pages/(home).page.ts`        | Home: Trellis first, then the components                                  |
| `/trellis/...`              | `pages/trellis.page.ts`       | `content/trellis/**`: introduction, guides, applications, packages        |
| `/ng-primitives/...`        | `pages/ng-primitives.page.ts` | `content/ng-primitives/**`: the guides of ng-primitives and of its styles |
| `/ng-primitives/components` | `pages/ng-primitives.page.ts` | Grid of the components (`pages/ng-primitives/components/index.page.ts`)   |
| `.../components/<name>`     | `pages/ng-primitives.page.ts` | `content/ng-primitives/components/<name>.md`: playground, examples, API   |

Trellis and ng-primitives are two separate documentations, each with its own sidebar: the components
are used without the application too. The sidebar of each one lists its folders, in order, with
their title (`injectSections`): a new folder is not shown until it is added to its layout.

`components/app-page-layout.ts` is the layout of both sections: a flat sidebar on the left (one
title per folder or package, then its links), the page in the center, the headings of the page on
the right ("On this page"). The grid takes the whole width.

The site uses the libraries it documents: the chrome is built with `mg*` components, and
`src/mg.css` imports the CSS of `@mgremy/styles` from its sources.

The colors of the site are its own "ink" palette (`src/styles.css`), distinct from the neutral grays
of the components so that their colors and contrasts stay readable: `page` (background), `ink`
(text, with its opacities: `text-ink/70`), `surface` (code blocks and previews) and `line`
(borders). They flip with the theme, so the chrome needs no `dark:` variant.

## Pages

Front matter of a page:

```yaml
---
name: Button # Label in the sidebar and on the grid
order: 1 # Position in its section, the index first
package: 'ng-primitives' # Section in the sidebar (component pages)
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/ng-primitives/button'
primitiveUrl: 'https://angularprimitives.com/primitives/button'
---
```

`sourceUrl` and `primitiveUrl` add links next to the title. A folder `index.md` is its "Overview"
link.

A component page is:

```markdown
# Button

Description.

## Playground

<app-playground name="button"></app-playground>

<app-examples name="button"></app-examples>

## API

<app-metadata name="button"></app-metadata>
```

The `app-*` tags are Angular elements (`app.config.ts`), so they work inside the rendered Markdown.
They dispatch an event when loaded, so that the anchors and "On this page" include their headings.

## llms.txt

`llms-plugin.ts`, a Vite plugin, publishes the documentation for the AI agents:

| File                                                | Content                           |
| --------------------------------------------------- | --------------------------------- |
| `<page>.md`                                         | The Markdown of each page         |
| `/trellis/back/llms.txt`, `/trellis/front/llms.txt` | The list of the pages of one side |
| `llms-full.txt`, next to them                       | The same pages, in one file       |

The introduction and the guides are in both, ng-primitives is in the front. In the Markdown, the
`app-*` elements are replaced by what they show: the source of the playground and of the examples,
the API from the metadata. The description of a page is its first paragraph. A new folder of pages
must be added to `DOCUMENTATIONS`, as in the sidebar.

The links hold `__SITE_URL__` in the build: nginx replaces it by the address of the request, so that
the same image works on `doc.*` and on `next.doc.*`. The proxy must pass `Host` and
`X-Forwarded-Proto`.

The overview pages link to these files with `<a href="..." download>`: without `download`, the
router of the site would take the link.

## Playgrounds

`src/playgrounds/<component>.ts` renders the component, with its inputs bound to inputs of the
playground component:

```typescript
/** Directive whose inputs the playground controls drive */
export const directive = 'MgButton';

@Component({
  imports: [MgButton],
  template: `<button
    mgButton
    [variant]="variant()"
    [size]="size()"
    [disabled]="disabled()">
    Button
  </button>`,
})
export default class Button {
  readonly variant = input<MgButtonConfig['variant']>('default');
  readonly size = input<MgButtonConfig['size']>('md');
  readonly disabled = input<boolean | 'soft'>(false);
}
```

- `<app-playground>` shows one control per playground input of `directive` (from the metadata) that
  the component declares: a combobox for a union, a switch for a boolean, an input for a string or a
  number.
- The code below the preview is the template, with `[name]="name()"` replaced by the current value,
  default values left out: keep that binding form.
- The grid of the components renders the same component with its default inputs, scaled down to fit
  (`app-thumbnail`). Overlays (dialog, menu, toast...) only show their trigger.
- One playground per component. Examples (`src/examples/<component>/<name>.ts`, rendered by
  `<app-examples>`) are kept for what the playground cannot show (accordion orientation, range and
  swatch pickers).

## Metadata generator

`tools/trellis-plugin` holds the `component-metadata-generator`, a sync generator of the
documentation build. It parses every directive of `ng-primitives` and `ng-primitives-extended` with
ts-morph and writes `tmp/packages/angular/<package>/metadata/<component>.json`: selector,
`exportAs`, slot, inputs and outputs, own and forwarded.

- Types are resolved with the type checker: `input<ButtonVariant>()` lists the values of the recipe.
- Forwarded inputs are resolved on the ng-primitives directive (public alias included), with their
  JSDoc.
- Descriptions and `@default`, `@deprecated`, `@see` come from the JSDoc; `@playground` adds
  forwarded inputs to the playground ([components.md](components.md#jsdoc)).

It runs with `pnpm exec nx sync` (also in the CI, before the build) and automatically when the build
asks for it (`sync.applyChanges`).

## Pitfalls

- Adding, moving or deleting a Markdown file is not seen by a running server, even after a restart:
  Vite keeps the list of the content files in its cache. Stop the server, delete
  `node_modules/.vite` and `apps/documentation/node_modules/.vite`, start it again.
- After a change of the generator, run `pnpm exec nx reset` before `nx sync`: Nx keeps the previous
  plugin in its daemon.
- The headings rendered by a component (date picker label) are skipped by the anchors and "On this
  page" only inside `app-playground` and `app-example`.
- Inline code is escaped by the renderer: write `<html>` as it is, an entity (`&lt;`) shows as text.
- A code block in a language Shiki did not load makes the page fail: add the language to
  `additionalLangs` in `vite.config.ts`.
