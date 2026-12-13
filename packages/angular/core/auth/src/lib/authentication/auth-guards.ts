import { requestedUrl, toUrlTree } from '../navigation';
import { AUTH_SERVICE } from './auth-service';

import { inject } from '@angular/core';
import { GuardResult, Router } from '@angular/router';

/** A guard for `canMatch`, which runs before the code of the route is downloaded, or for `canActivate`. */
export type AuthGuardFn = () => Promise<GuardResult>;

/** Options of `anonymousGuard`. */
export interface AnonymousGuardOptions {
  /** Where a signed-in user is sent, `/` by default */
  redirectTo?: string | string[];
}

/**
 * Lets the signed-in users in. The others go to the login, then come back to the page they asked for.
 *
 * @returns Whether the user is signed in
 *
 * @example
  { path: 'account', canMatch: [authenticatedGuard], loadChildren: () => import('./account.routes') }
 */
export const authenticatedGuard: AuthGuardFn = async () => {
  const auth = inject(AUTH_SERVICE);
  const url = requestedUrl(inject(Router));

  await auth.whenReady();
  if (!auth.isAuthenticated()) await auth.login(url);

  return auth.isAuthenticated();
};

/**
 * Creates a guard letting only the anonymous users in. The others are redirected.
 *
 * @param options - Where the signed-in users go
 * @returns The guard
 *
 * @example
  { path: 'welcome', canMatch: [anonymousGuard({ redirectTo: '/dashboard' })], component: Welcome }
 */
export function anonymousGuard(options: AnonymousGuardOptions = {}): AuthGuardFn {
  return async () => {
    const auth = inject(AUTH_SERVICE);
    const router = inject(Router);

    await auth.whenReady();

    return auth.isAuthenticated() ? toUrlTree(router, options.redirectTo ?? '/') : true;
  };
}
