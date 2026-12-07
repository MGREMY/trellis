import { BellItem, NotificationCenter } from './notification-center';
import { NotificationsApi } from './notifications.api';

import { LocalizedDatePipe } from '@mgremy/core/pipes';
import { MgButton } from '@mgremy/ng-primitives/button';
import { MgPopover, MgPopoverTrigger } from '@mgremy/ng-primitives/popover';

import { NgIcon, provideIcons } from '@ng-icons/core';
import { heroBell } from '@ng-icons/heroicons/outline';
import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { toUrlTree } from '@sandbox/platform';

/** Notifications of the user, in a popover */
@Component({
  selector: 'app-notification-bell',
  imports: [
    LocalizedDatePipe,
    MgButton,
    MgPopover,
    MgPopoverTrigger,
    NgIcon,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './notification-bell.html',
  providers: [NotificationsApi, NotificationCenter, provideIcons({ heroBell })],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationBell {
  private readonly _router = inject(Router);
  protected readonly center = inject(NotificationCenter);

  protected readonly items = computed(() =>
    this.center.items().map(({ notification, rendered }) => ({
      notification,
      rendered,
      link: rendered.link && toUrlTree(this._router, rendered.link),
    }))
  );

  protected open({ notification }: Pick<BellItem, 'notification'>): void {
    if (!notification.isRead) this.center.markRead(notification.id);
  }
}
