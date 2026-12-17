import { AuthClient } from '../authentication/auth-service';
import { IS_USER_REQUEST } from './bff-context';

import { BffUserSchema } from '@mgremy/core/models';

import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { DOCUMENT, inject } from '@angular/core';
import { catchError, map, of, throwError } from 'rxjs';

// The extra fields of the BFF are kept for the `parse` of the application
const LooseBffUserSchema = BffUserSchema.loose();

/** Endpoints of the BFF. */
export interface BffClientOptions {
  /** Returns the user of the session, 401 when there is none. `/bff/user` by default */
  userUrl?: string;
  /** Starts the login, then comes back to its `returnUrl` query parameter. `/bff/login` by default */
  loginUrl?: string;
}

/**
 * Client of a BFF (Backend For Frontend): the session is a cookie the browser cannot read, login and logout are
 * redirections. Requires `provideHttpClient()`, with `bffInterceptor` in its interceptors.
 *
 * @param options - Endpoints of the BFF
 * @returns The `client` of `createAuth()`
 *
 * @example
  createAuth({ client: bffClient({ userUrl: '/auth/me' }) });
 */
export function bffClient(options: BffClientOptions = {}): () => AuthClient {
  const { userUrl = '/bff/user', loginUrl = '/bff/login' } = options;

  return () => {
    const http = inject(HttpClient);
    const document = inject(DOCUMENT);
    let logoutUrl: string | undefined;

    const leaveTo = (url: string) => {
      document.location.href = url;
      // The page is leaving: settling would let the router go on and show another page meanwhile
      return new Promise<never>(() => undefined);
    };

    return {
      loadUser: () =>
        http.get(userUrl, { context: new HttpContext().set(IS_USER_REQUEST, true) }).pipe(
          map((response) => {
            const user = LooseBffUserSchema.parse(response);
            logoutUrl = user.logoutUrl;
            return user;
          }),
          catchError((error: unknown) =>
            error instanceof HttpErrorResponse && error.status === 401
              ? of(undefined)
              : throwError(() => error)
          )
        ),
      login: (returnUrl) => leaveTo(`${loginUrl}?returnUrl=${encodeURIComponent(returnUrl)}`),
      logout: () => (logoutUrl === undefined ? undefined : leaveTo(logoutUrl)),
    };
  };
}
