import { MgButton } from '@mgremy/ng-primitives/button';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/** Shown for an unknown URL, and for a module that is not active */
@Component({
  selector: 'app-not-found-page',
  imports: [MgButton, RouterLink, TranslatePipe],
  template: `
    <h1 class="text-2xl font-semibold">{{ 'shell.not_found.title' | translate }}</h1>
    <p class="my-4">{{ 'shell.not_found.text' | translate }}</p>
    <a
      mgButton
      routerLink="/"
      >{{ 'shell.not_found.back' | translate }}</a
    >
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotFoundPage {}
