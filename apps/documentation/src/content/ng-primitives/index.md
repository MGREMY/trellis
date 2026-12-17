---
name: Overview
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/ng-primitives'
---

# ng-primitives

**@mgremy/ng-primitives** styles the headless components of
[ng-primitives](https://angularprimitives.com): each `mg*` directive wraps its `ngp*` counterpart
(behavior, accessibility, forms support) and adds the classes of its style recipe. The recipes and
their compiled CSS live in **@mgremy/styles**.

Every component can be tried in [Components](/ng-primitives/components).

## Installation

```bash
pnpm add @mgremy/ng-primitives @mgremy/styles
```

The other dependencies (Angular CDK, ng-primitives, cva) are peer dependencies, installed by pnpm
and npm. **@mgremy/styles** is listed because the application imports its CSS, and pnpm only lets an
application import its own dependencies: add **ng-primitives** too if you import it directly. The
`@mgremy/*` packages are released together: keep them all at the same version.

The extended components (loader, navbar, table) are in a separate package, see
[Extended](/ng-primitives/extended).

## CSS

Import the library CSS in the global stylesheet of the application:

```css
@import '@mgremy/styles';
```

**@mgremy/styles** is plain CSS, already compiled: the application does not need Tailwind. Its
classes are prefixed with `mg` (`mg:bg-neutral-100`), so they never collide with the application
ones, and they are declared in the `components` layer: the styles of the application always win.

The library does not reset the browser styles (no preflight): use the reset of your choice. With
Tailwind, its preflight is that reset; import Tailwind before the library:

```css
@import 'tailwindcss';
@import '@mgremy/styles';
```

## For the AI agents

The components are in the documentation of the front, as plain Markdown to download:

- <a href="/trellis/front/llms.txt" download="trellis-front-llms.txt">llms.txt</a>: the list of the
  pages;
- <a href="/trellis/front/llms-full.txt" download="trellis-front-llms-full.txt">llms-full.txt</a>:
  all the pages in one file.
