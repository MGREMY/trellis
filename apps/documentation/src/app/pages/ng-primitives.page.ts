import { AppPageLayout } from '../components/app-page-layout';
import { SidebarSection } from '../components/app-sidebar';
import { injectComponents } from '../data/components';
import { injectSections } from '../data/sections';

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';

/**
 * Documentation of ng-primitives and its styles (src/content/ng-primitives), with the grid of the components and a page
 * per component. The grid takes the whole width, the other pages have the navigation and the headings on their sides.
 */
@Component({
  imports: [AppPageLayout, RouterOutlet],
  template: `
    <app-page-layout
      [sections]="sections"
      [wide]="isGrid()">
      <router-outlet />
    </app-page-layout>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class NgPrimitivesPage {
  private readonly _router = inject(Router);

  protected readonly isGrid = toSignal(
    this._router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this._isGridUrl(this._router.url))
    ),
    { initialValue: this._isGridUrl(this._router.url) }
  );

  /** The guides, then the components, one section per package */
  protected readonly sections: SidebarSection[] = [
    ...injectSections('ng-primitives', [
      { folder: '', title: 'Guide' },
      { folder: 'styles', title: 'Styles' },
    ]),
    {
      title: 'Components',
      links: [{ label: 'All components', path: '/ng-primitives/components' }],
    },
    ...this._buildComponentSections(),
  ];

  private _buildComponentSections(): SidebarSection[] {
    const components = injectComponents();
    const packages = [...new Set(components.map((component) => component.package))].sort();

    return packages.map((title) => ({
      title,
      links: components
        .filter((component) => component.package === title)
        .map((component) => ({
          label: component.name,
          path: `/ng-primitives/components/${component.slug}`,
        })),
    }));
  }

  private _isGridUrl(url: string): boolean {
    return url.split(/[?#]/)[0].replace(/\/$/, '') === '/ng-primitives/components';
  }
}
