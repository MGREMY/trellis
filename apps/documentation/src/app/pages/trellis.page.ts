import { AppPageLayout } from '../components/app-page-layout';
import { injectSections } from '../data/sections';

import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/** Documentation of Trellis: the application, its libraries and its generators (src/content/trellis) */
@Component({
  imports: [AppPageLayout, RouterOutlet],
  template: `
    <app-page-layout [sections]="sections">
      <router-outlet />
    </app-page-layout>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class TrellisPage {
  protected readonly sections = injectSections('trellis', [
    { folder: '', title: 'Getting started' },
    { folder: 'guides', title: 'Guides' },
    { folder: 'back/application', title: 'Back-end application' },
    { folder: 'back/module', title: 'Back-end module' },
    { folder: 'back/packages', title: '.NET packages' },
    { folder: 'front/application', title: 'Front-end application' },
    { folder: 'front/module', title: 'Front-end module' },
    { folder: 'front/packages', title: 'Angular packages' },
  ]);
}
