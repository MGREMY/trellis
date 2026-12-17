---
name: Usage
order: 1
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/ng-primitives'
---

# Usage

Import the directives of a component from its own entry point (`@mgremy/ng-primitives/<component>`)
and put them on your own elements:

```typescript
import { MgButton } from '@mgremy/ng-primitives/button';

@Component({
  imports: [MgButton],
  template: `<button
    mgButton
    variant="primary"
    size="sm">
    Save
  </button>`,
})
export class SaveButton {}
```

The directives forward the inputs and outputs of ng-primitives under their own prefix:
`ngpSwitchChecked` becomes `mgSwitchChecked`. The API section of each component page lists them.

Components with several parts (accordion, dialog, date picker...) take their variant on the root
directive only: the parts follow it.

```angular-html
<div
  mgAccordion
  variant="primary">
  <div
    mgAccordionItem
    mgAccordionItemValue="item-1">
    ...
  </div>
</div>
```

Most directives expose the state of ng-primitives as `state`, to read in the template through their
exported name:

```angular-html
<div
  mgAccordionItem
  mgAccordionItemValue="item-1"
  #item="mgAccordionItem">
  {{ item.state().open() ? 'Opened' : 'Closed' }}
</div>
```

Your own directives can have application-wide defaults too, with **createMgConfig()** of
**@mgremy/ng-primitives**, which creates the config provider of every component:

```typescript
export const [provideCardConfig, injectCardConfig] = createMgConfig<{ bordered: boolean }>('card', {
  bordered: true,
});
```

Variants, dark mode and customization are described in [Theming](/ng-primitives/styles/theming).
