import {
  injectMenuTriggerState,
  NgpMenuTrigger,
  provideMenuTriggerState,
} from 'ng-primitives/menu';

import { Directive } from '@angular/core';

/** Element that opens a menu */
@Directive({
  selector: '[mgMenuTrigger]',
  providers: [provideMenuTriggerState()],
  hostDirectives: [
    {
      directive: NgpMenuTrigger,
      inputs: [
        'ngpMenuTrigger:mgMenuTrigger',
        'ngpMenuTriggerDisabled:mgMenuTriggerDisabled',
        'ngpMenuTriggerPlacement:mgMenuTriggerPlacement',
        'ngpMenuTriggerOffset:mgMenuTriggerOffset',
        'ngpMenuTriggerFlip:mgMenuTriggerFlip',
        'ngpMenuTriggerShift:mgMenuTriggerShift',
        'ngpMenuTriggerContainer:mgMenuTriggerContainer',
        'ngpMenuTriggerScrollBehavior:mgMenuTriggerScrollBehavior',
        'ngpMenuTriggerCooldown:mgMenuTriggerCooldown',
        'ngpMenuTriggerContext:mgMenuTriggerContext',
        'ngpMenuTriggerOpenTriggers:mgMenuTriggerOpenTriggers',
        'ngpMenuTriggerShowDelay:mgMenuTriggerShowDelay',
        'ngpMenuTriggerHideDelay:mgMenuTriggerHideDelay',
      ],
    },
  ],
  exportAs: 'mgMenuTrigger',
})
export class MgMenuTrigger {
  readonly state = injectMenuTriggerState();
}
