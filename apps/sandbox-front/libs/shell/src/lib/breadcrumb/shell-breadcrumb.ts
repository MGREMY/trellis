import { CURRENT_LOCALE, TRANSLATION_SERVICE } from '@mgremy/core';
import { injectBreadcrumb } from '@mgremy/core/modules';
import {
  MgBreadcrumb,
  MgBreadcrumbItem,
  MgBreadcrumbLink,
  MgBreadcrumbList,
  MgBreadcrumbPage,
  MgBreadcrumbSeparator,
} from '@mgremy/ng-primitives/breadcrumb';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';

/** Path to the current page, from the `data.breadcrumb` of the routes */
@Component({
  selector: 'app-shell-breadcrumb',
  imports: [
    MgBreadcrumb,
    MgBreadcrumbItem,
    MgBreadcrumbLink,
    MgBreadcrumbList,
    MgBreadcrumbPage,
    MgBreadcrumbSeparator,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './shell-breadcrumb.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellBreadcrumb {
  private readonly _translation = inject(TRANSLATION_SERVICE);
  private readonly _locale = inject(CURRENT_LOCALE);
  private readonly _router = inject(Router);
  private readonly _items = injectBreadcrumb();

  protected readonly items = computed(() => {
    // The labels follow the language
    this._locale();

    return this._items().map(({ label, url }) => ({
      label: this._toText(label),
      url,
      link: this._router.parseUrl(url),
    }));
  });

  // A label is a key or a text: a blog named "blogs" would find the object holding the translations of the module
  private _toText(label: string): string {
    const text: unknown = label && this._translation.instant(label);

    return typeof text === 'string' ? text : label;
  }
}
