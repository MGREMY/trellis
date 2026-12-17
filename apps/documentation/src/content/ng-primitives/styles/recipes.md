---
name: Recipes
order: 3
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/styles/src/lib'
---

# Recipes

A recipe is a function that returns the classes of a component. The directives call them for you.
Call one yourself to give the same look to an element that has no directive.

## Use a recipe

Every recipe is exported by **@mgremy/styles**:

```typescript
import { avatar } from '@mgremy/styles';

@Component({
  selector: 'app-initials',
  template: `<span [class]="classes">MG</span>`,
})
export class Initials {
  protected readonly classes = avatar({ variant: 'primary' });
}
```

The stylesheet you already import, `@mgremy/styles`, contains the classes of every recipe: there is
nothing to add to your Tailwind configuration.

A recipe has no default option: `button()` gives the shape of a button, without its colors nor its
size. Pass each option.

```typescript
button({ variant: 'primary', size: 'sm' });
```

## Recipe or directive

Prefer the directive when there is one. A recipe only gives classes:

|                                            | Directive | Recipe |
| ------------------------------------------ | --------- | ------ |
| Colors, sizes, dark mode                   | yes       | yes    |
| Hovered, pressed, open and disabled styles | yes       | no     |
| Keyboard, focus and ARIA attributes        | yes       | no     |
| Defaults of `provideMgButtonConfig()`      | yes       | no     |
| `data-mg-slot`, to style it from a parent  | yes       | no     |

The states are attributes that ng-primitives sets on the element, such as `data-hover`. The classes
are there, but without the directive nothing sets the attribute.

## Names

The recipe has the name of its directive, without `mg`: `button` for `mgButton`, `accordionTrigger`
for `mgAccordionTrigger`. `mgSwitch` is the exception: `switch` is a reserved word, its recipe is
`switchRoot`.

Unlike the directives, each part takes its own `variant`: a recipe does not know its parent.

## Types

The options of a component have a type, for an input of your own:

```typescript
import { button, type ButtonVariant } from '@mgremy/styles';

readonly variant = input<ButtonVariant>('default');

protected readonly classes = computed(() => button({ variant: this.variant(), size: 'md' }));
```

| Type             | What it is                                    |
| ---------------- | --------------------------------------------- |
| `ButtonVariant`  | The values of `variant`                       |
| `ButtonSize`     | The values of `size`, when the recipe has one |
| `ButtonVariants` | All the options of the recipe                 |

## Change the result

Put your own Tailwind classes next to the recipe. They win, because they are in a later layer:

```angular-html
<span
  class="size-12"
  [class]="classes">
  MG
</span>
```

The classes of the library are prefixed with `mg:`. Never write them yourself: only those used by a
recipe are in the stylesheet. Write `size-12`, not `mg:size-12`.

## Write your own

For a component of your application, write a recipe the same way, with [cva](https://cva.style) and
the classes of your Tailwind, without prefix:

```typescript
import { cva, type VariantProps } from 'class-variance-authority';

export const card = cva('rounded-lg p-4 text-sm ring-1', {
  variants: {
    variant: {
      default:
        'bg-white text-neutral-900 ring-black/10 dark:bg-neutral-900 dark:text-neutral-100 dark:ring-white/10',
      primary: 'bg-sky-500/10 text-sky-700 ring-sky-500/20 dark:bg-sky-500/20 dark:text-sky-300',
    },
  },
  defaultVariants: { variant: 'default' },
});

export type CardVariant = NonNullable<VariantProps<typeof card>['variant']>;
```

The shades of the library are in the [palette](/ng-primitives/styles/palette): with the same ones,
your component matches the others. Your `dark:` variant must follow the class set by the theme, see
[Theme](/trellis/front/packages/theme).
