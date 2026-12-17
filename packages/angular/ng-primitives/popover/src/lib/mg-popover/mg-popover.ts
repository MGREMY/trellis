import { createMgConfig } from '@mgremy/ng-primitives';
import { popover, type PopoverVariant } from '@mgremy/styles';
import { injectPopoverState, NgpPopover, providePopoverState } from 'ng-primitives/popover';

import { computed, Directive, input } from '@angular/core';

/** Default values of the popover inputs, overridable through the application config */
export type MgPopoverConfig = {
  variant: PopoverVariant;
};

/** Provides and injects the popover config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgPopoverConfig, injectMgPopoverConfig] = createMgConfig<MgPopoverConfig>(
  'popover',
  { variant: 'default' }
);

/** Root of the popover: a floating panel anchored to its trigger */
@Directive({
  selector: '[mgPopover]',
  providers: [providePopoverState()],
  host: {
    'data-mg-slot': 'popover',
    '[class]': 'classes()',
  },
  hostDirectives: [NgpPopover],
  exportAs: 'mgPopover',
})
export class MgPopover {
  readonly config = injectMgPopoverConfig();
  readonly state = injectPopoverState();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<PopoverVariant>(this.config.variant);

  protected readonly classes = computed(() => popover({ variant: this.variant() }));
}
