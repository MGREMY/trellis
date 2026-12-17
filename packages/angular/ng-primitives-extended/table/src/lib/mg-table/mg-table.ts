import { createMgConfig } from '@mgremy/ng-primitives';
import { table, type TableVariant } from '@mgremy/styles';

import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, TemplateRef } from '@angular/core';

/** Default values of the table, provided with {@link provideMgTableConfig}. */
export type MgTableConfig = {
  variant: TableVariant;
};

/** Provides and injects the table configuration (`variant`). */
export const [provideMgTableConfig, injectMgTableConfig] = createMgConfig<MgTableConfig>('table', {
  variant: 'default',
});

/** Table rendering a header, a body row per data item and a footer from templates. */
@Component({
  selector: 'mg-table, table[mgTable]',
  imports: [NgTemplateOutlet],
  template: `
    <thead>
      <ng-container [ngTemplateOutlet]="tableHeader()" />
    </thead>
    <tbody>
      @for (item of data(); track $index) {
        <ng-container
          [ngTemplateOutlet]="tableBody()"
          [ngTemplateOutletContext]="{ $implicit: item }" />
      }
    </tbody>
    <tfoot>
      <ng-container [ngTemplateOutlet]="tableFooter()" />
    </tfoot>
  `,
  providers: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class]': 'classes()',
  },
})
export class MgTable {
  readonly config = injectMgTableConfig();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<TableVariant>(this.config.variant);
  /** Template of the header rows. */
  readonly tableHeader = input<TemplateRef<unknown>>();
  /** Template of one body row, receiving the data item as implicit context. */
  readonly tableBody = input<TemplateRef<unknown>>();
  /** Template of the footer rows. */
  readonly tableFooter = input<TemplateRef<unknown>>();

  /** Items of the table: the body template is rendered once per item. */
  readonly data = input<unknown[]>();

  protected readonly classes = computed(() => table({ variant: this.variant() }));
}
