import { createMgConfig } from '@mgremy/ng-primitives';
import { toast, type ToastVariant } from '@mgremy/styles';
import { NgpToast } from 'ng-primitives/toast';

import { computed, Directive, input } from '@angular/core';

/** Default values of the toast inputs, overridable through the application config */
export type MgToastConfig = {
  variant: ToastVariant;
};

/** Provides and injects the toast config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgToastConfig, injectMgToastConfig] = createMgConfig<MgToastConfig>('toast', {
  variant: 'default',
});

/** Toast: a short message temporarily displayed above the page */
@Directive({
  selector: '[mgToast]',
  host: {
    'data-mg-slot': 'toast',
    '[class]': 'classes()',
  },
  hostDirectives: [NgpToast],
  exportAs: 'mgToast',
})
export class MgToast {
  readonly config = injectMgToastConfig();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<ToastVariant>(this.config.variant);

  protected readonly classes = computed(() => toast({ variant: this.variant() }));
}
