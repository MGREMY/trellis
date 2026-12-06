import { MgButton } from '@mgremy/ng-primitives/button';

import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';

/** Sandbox page: tries the `@mgremy/*` libraries from their sources */
@Component({
  selector: 'app-root',
  imports: [MgButton],
  templateUrl: './app.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  protected readonly count = signal(0);
  protected readonly label = computed(() => `Clicked ${this.count()} times`);

  protected increment(): void {
    this.count.update((count) => count + 1);
  }
}
