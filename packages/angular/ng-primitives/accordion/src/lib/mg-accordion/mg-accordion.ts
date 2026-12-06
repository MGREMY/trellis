import { createMgConfig } from '@mgremy/ng-primitives';
import { accordion, type AccordionVariant } from '@mgremy/styles';
import { injectAccordionState, NgpAccordion, provideAccordionState } from 'ng-primitives/accordion';

import { computed, Directive, input } from '@angular/core';

/** Default values of the accordion inputs, overridable through the application config */
export type MgAccordionConfig = {
  variant: AccordionVariant;
};

/** Provides and injects the accordion config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgAccordionConfig, injectMgAccordionConfig] =
  createMgConfig<MgAccordionConfig>('accordion', { variant: 'default' });

/** Root of the accordion: its variant is the default variant of its items, triggers and contents */
@Directive({
  selector: '[mgAccordion]',
  providers: [provideAccordionState()],
  host: {
    'data-mg-slot': 'accordion',
    '[class]': 'classes()',
  },
  hostDirectives: [
    {
      directive: NgpAccordion,
      inputs: [
        'ngpAccordionType:mgAccordionType',
        'ngpAccordionCollapsible:mgAccordionCollapsible',
        'ngpAccordionValue:mgAccordionValue',
        'ngpAccordionDisabled:mgAccordionDisabled',
        'ngpAccordionOrientation:mgAccordionOrientation',
      ],
      outputs: ['ngpAccordionValueChange:mgAccordionValueChange'],
    },
  ],
  exportAs: 'mgAccordion',
})
export class MgAccordion {
  readonly config = injectMgAccordionConfig();
  readonly state = injectAccordionState();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<AccordionVariant>(this.config.variant);

  protected readonly classes = computed(() => accordion({ variant: this.variant() }));
}
