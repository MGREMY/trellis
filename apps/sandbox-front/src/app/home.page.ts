import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-home-page',
  imports: [TranslatePipe],
  template: `
    <h1 class="mb-4 text-2xl font-semibold">{{ 'home.title' | translate }}</h1>
    <p>{{ 'home.text' | translate }}</p>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePage {}
