import { Router, UrlTree } from '@angular/router';

/** URL asked by the current navigation: a `canMatch` guard does not receive it. */
export function requestedUrl(router: Router): string {
  return router.serializeUrl(router.currentNavigation()?.initialUrl ?? router.parseUrl('/'));
}

/** URL tree of a redirection, given as a URL or as router commands. */
export function toUrlTree(router: Router, redirectTo: string | string[]): UrlTree {
  return Array.isArray(redirectTo) ? router.createUrlTree(redirectTo) : router.parseUrl(redirectTo);
}
