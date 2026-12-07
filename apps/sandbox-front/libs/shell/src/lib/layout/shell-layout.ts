import { ShellBreadcrumb } from '../breadcrumb/shell-breadcrumb';
import { ShellNav } from '../nav/shell-nav';
import { NotificationBell } from '../notifications/notification-bell';
import { GlobalSearch } from '../search/global-search';
import { LanguageMenu } from './language-menu';

import { THEME_SERVICE } from '@mgremy/core';
import { MgButton } from '@mgremy/ng-primitives/button';

import { NgIcon, provideIcons } from '@ng-icons/core';
import { heroMoon } from '@ng-icons/heroicons/outline';
import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { injectAuth } from '@sandbox/platform';

/** What surrounds every page: navigation, breadcrumb, search, notifications and preferences */
@Component({
  selector: 'app-shell-layout',
  imports: [
    GlobalSearch,
    LanguageMenu,
    MgButton,
    NgIcon,
    NotificationBell,
    RouterLink,
    RouterOutlet,
    ShellBreadcrumb,
    ShellNav,
    TranslatePipe,
  ],
  templateUrl: './shell-layout.html',
  providers: [provideIcons({ heroMoon })],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellLayout {
  protected readonly auth = injectAuth();
  protected readonly theme = inject(THEME_SERVICE);
}
