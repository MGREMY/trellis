import { NgpDatePickerCellRender } from 'ng-primitives/date-picker';

import { Directive } from '@angular/core';

/** Renders the cells of the calendar grid */
@Directive({
  selector: '[mgDatePickerCellRender]',
  providers: [],
  hostDirectives: [NgpDatePickerCellRender],
  exportAs: 'mgDatePickerCellRender',
})
export class MgDatePickerCellRender {}
