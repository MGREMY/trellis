---
name: Palette
order: 2
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/styles/src/lib'
---

# Palette

The components use the [Tailwind palette](https://tailwindcss.com/docs/colors) directly: each
variant is one color, always used with the same shades.

## Colors

<app-palette></app-palette>

## Shades

| Usage                        | Light                         | Dark                                |
| ---------------------------- | ----------------------------- | ----------------------------------- |
| Colored background           | `<color>-500` at 10 %         | `<color>-500` at 20 %               |
| Colored background, hovered  | `<color>-500` at 20 %         | `<color>-500` at 30 %               |
| Colored background, pressed  | `<color>-500` at 30 %         | `<color>-500` at 40 %               |
| Text on a colored background | `<color>-700`                 | `<color>-300`                       |
| Focus border                 | `<color>-500` at 40 %         | `<color>-500` at 40 %               |
| Focus ring                   | `<color>-500` at 20 %         | `<color>-500` at 40 %               |
| Default background           | `neutral-100`                 | `neutral-800`                       |
| Default text                 | `neutral-900`                 | `neutral-100`                       |
| Muted text                   | `neutral-500`                 | `neutral-400`                       |
| Field border                 | `neutral-200`                 | `white` at 15 %                     |
| Surface (popover, dialog...) | `white`, ring `black` at 10 % | `neutral-900`, ring `white` at 10 % |

## Changing a color

The colors are theme variables prefixed with `mg`: override one to change it everywhere in the
library.

```css
:root {
  --mg-color-sky-500: oklch(0.6 0.2 260);
}
```

Every shade of a variant must be overridden to keep the light and dark styles consistent
(`--mg-color-sky-300`, `--mg-color-sky-500` and `--mg-color-sky-700` for `primary`).
