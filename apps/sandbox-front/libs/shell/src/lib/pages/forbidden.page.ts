import { MgButton } from '@mgremy/ng-primitives/button';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/** Shown at the URL of a page that the user cannot access: reloading it tries again */
@Component({
  selector: 'app-forbidden-page',
  imports: [MgButton, RouterLink, TranslatePipe],
  template: `
    <h1 class="text-2xl font-semibold">{{ 'shell.forbidden.title' | translate }}</h1>
    <p class="my-4">{{ 'shell.forbidden.text' | translate }}</p>
    <a
      mgButton
      routerLink="/"
      >{{ 'shell.forbidden.back' | translate }}</a
    >
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForbiddenPage {}
