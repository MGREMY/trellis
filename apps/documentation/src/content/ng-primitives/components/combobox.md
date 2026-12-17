---
name: 'Combobox'
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/ng-primitives/combobox'
primitiveUrl: 'https://angularprimitives.com/primitives/combobox'
package: 'ng-primitives'
---

# Combobox

The Combobox primitive is a combination of a dropdown and an input field. It allows users to select
from a list of options while filtering the list based on their input.

## Playground

<app-playground name="combobox"></app-playground>

## Filtering

**comboboxValue()** creates the signals holding the text of the input and the selected value, and
**comboboxFilter()** filters the options with them. By default the options are strings: for objects,
give it a `valueMapper` (the text of an option) and a `filterMapper` (whether an option matches).

```typescript
readonly combobox = comboboxValue<string>();
readonly filter = comboboxFilter({
  options: ['option 1', 'option 2'],
  inputValue: this.combobox.input,
  value: this.combobox.value,
});
```

Show `filter.filteredOptions()`, and call `onFilterChange($event)` on the `input` event of the
input, `onValueChange(value)` when a value is selected and `onOpenChange(open)` when the dropdown
opens or closes.

## API

<app-metadata name="combobox"></app-metadata>
