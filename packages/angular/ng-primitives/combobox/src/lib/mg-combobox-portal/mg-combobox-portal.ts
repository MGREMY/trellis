import { NgpComboboxPortal } from 'ng-primitives/combobox';

import { Directive } from '@angular/core';

/** Renders the dropdown of a combobox outside of its place in the DOM */
@Directive({
  selector: '[mgComboboxPortal]',
  hostDirectives: [NgpComboboxPortal],
  exportAs: 'mgComboboxPortal',
})
export class MgComboboxPortal {}
