import { toSections } from './nav-sections';

import { injectNav } from '@mgremy/core/modules';

import { NgIcon, provideIcons } from '@ng-icons/core';
import { heroBookOpen, heroDocumentText } from '@ng-icons/heroicons/outline';
import { TranslatePipe } from '@ngx-translate/core';

import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

/** Navigation of the active modules, as a tree */
@Component({
  selector: 'app-shell-nav',
  imports: [NgIcon, NgTemplateOutlet, RouterLink, RouterLinkActive, TranslatePipe],
  templateUrl: './shell-nav.html',
  // The modules only give the name of their icon: add it here
  providers: [provideIcons({ heroBookOpen, heroDocumentText })],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellNav {
  private readonly _nav = injectNav();

  protected readonly sections = computed(() => toSections(this._nav()));
}
