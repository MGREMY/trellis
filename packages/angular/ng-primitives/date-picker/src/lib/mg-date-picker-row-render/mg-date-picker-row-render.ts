import { NgpDatePickerRowRender } from 'ng-primitives/date-picker';

import { Directive } from '@angular/core';

/** Renders the rows of the calendar grid */
@Directive({
  selector: '[mgDatePickerRowRender]',
  providers: [],
  hostDirectives: [NgpDatePickerRowRender],
  exportAs: 'mgDatePickerRowRender',
})
export class MgDatePickerRowRender {}
