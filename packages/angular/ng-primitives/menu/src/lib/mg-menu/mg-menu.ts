import { createMgConfig } from '@mgremy/ng-primitives';
import { menu, type MenuVariant } from '@mgremy/styles';
import { injectMenuState, NgpMenu, provideMenuState } from 'ng-primitives/menu';

import { computed, Directive, input } from '@angular/core';

/** Default values of the menu inputs, overridable through the application config */
export type MgMenuConfig = {
  variant: MenuVariant;
};

/** Provides and injects the menu config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgMenuConfig, injectMgMenuConfig] = createMgConfig<MgMenuConfig>('menu', {
  variant: 'default',
});

/** Root of the menu: the floating list of actions */
@Directive({
  selector: '[mgMenu]',
  providers: [provideMenuState()],
  host: {
    'data-mg-slot': 'menu',
    '[class]': 'classes()',
  },
  hostDirectives: [
    {
      directive: NgpMenu,
      inputs: ['ngpMenuWrap:mgMenuWrap'],
    },
  ],
  exportAs: 'mgMenu',
})
export class MgMenu {
  readonly config = injectMgMenuConfig();
  readonly state = injectMenuState();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<MenuVariant>(this.config.variant);

  protected readonly classes = computed(() => menu({ variant: this.variant() }));
}
