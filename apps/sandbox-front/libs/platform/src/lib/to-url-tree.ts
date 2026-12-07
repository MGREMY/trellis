import { Router, UrlTree } from '@angular/router';

/** Link given by a module, as a URL (`/blogs?page=2`) or as router commands. `routerLink` would encode the URL again */
export function toUrlTree(router: Router, link: string | string[]): UrlTree {
  return typeof link === 'string' ? router.parseUrl(link) : router.createUrlTree(link);
}
