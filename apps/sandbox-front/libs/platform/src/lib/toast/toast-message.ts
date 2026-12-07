import { toUrlTree } from '../to-url-tree';

import { MgToast } from '@mgremy/ng-primitives/toast';
import { injectToastContext } from 'ng-primitives/toast';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';

export interface ToastContext {
  readonly text: string;
  readonly params?: Readonly<Record<string, unknown>>;
  readonly link?: string | string[];
  readonly variant: 'success' | 'error' | 'info';
}

@Component({
  selector: 'app-toast-message',
  imports: [RouterLink, TranslatePipe],
  template: `
    @if (link) {
      <a
        class="underline"
        [routerLink]="link"
        >{{ context.text | translate: context.params }}</a
      >
    } @else {
      <p>{{ context.text | translate: context.params }}</p>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[attr.data-variant]': 'context.variant',
    class:
      'data-[variant=error]:text-red-700 data-[variant=success]:text-green-700 dark:data-[variant=error]:text-red-300 dark:data-[variant=success]:text-green-300',
  },
  hostDirectives: [MgToast],
})
export class ToastMessage {
  protected readonly context = injectToastContext<ToastContext>();
  protected readonly link = this.context.link && toUrlTree(inject(Router), this.context.link);
}
