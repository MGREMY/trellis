import { AuthGuardFn } from '../authentication/auth-guards';
import { AUTH_SERVICE } from '../authentication/auth-service';
import { requestedUrl, toUrlTree } from '../navigation';
import { AUTHORIZATION_SERVICE } from './authorization-service';
import { Requirement } from './requirement';

import { inject } from '@angular/core';
import { RedirectCommand, Router } from '@angular/router';

/** Options of `authorizedGuard`. */
export interface AuthorizedGuardOptions {
  /** Page shown to a signed-in user who lacks the right, the `forbiddenUrl` of `createAuthorization` by default */
  redirectTo?: string | string[];
}

/**
 * Creates a guard letting in the users who meet a requirement. An anonymous user goes to the login, then comes back to
 * the page they asked for. A signed-in user sees the forbidden page under the URL they asked for: reloading tries it
 * again.
 *
 * @param requirement - What the user must have
 * @param options - Page shown instead of the forbidden page
 * @returns The guard
 *
 * @example
  { path: 'users', canMatch: [authorizedGuard({ permissions: 'users:read' })], component: Users }
 */
export function authorizedGuard(
  requirement: Requirement,
  options: AuthorizedGuardOptions = {}
): AuthGuardFn {
  return async () => {
    const auth = inject(AUTH_SERVICE);
    const authorization = inject(AUTHORIZATION_SERVICE);
    const router = inject(Router);
    const url = requestedUrl(router);

    await authorization.whenReady();
    if (authorization.isAuthorized(requirement)) return true;

    if (!auth.isAuthenticated()) {
      await auth.login(url);
      if (!auth.isAuthenticated()) return false;

      await authorization.whenReady();
      if (authorization.isAuthorized(requirement)) return true;
    }

    return new RedirectCommand(
      toUrlTree(router, options.redirectTo ?? authorization.forbiddenUrl),
      // Not skipLocationChange: after a click in the application, it would keep the URL of the previous page
      { browserUrl: url }
    );
  };
}
