import { AUTH_SERVICE } from '../authentication/auth-service';
import { IS_USER_REQUEST } from './bff-context';

import { PlatformErrors } from '@mgremy/core/models';
import { hasProperty } from '@mgremy/core/utils';

import { PlatformLocation } from '@angular/common';
import {
  HttpContext,
  HttpContextToken,
  HttpErrorResponse,
  HttpEvent,
  HttpInterceptorFn,
  HttpRequest,
  HttpXsrfTokenExtractor,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, Observable, switchMap, throwError } from 'rxjs';

const IS_CSRF_RETRY = new HttpContextToken<boolean>(() => false);

/**
 * Handles the session errors of a BFF: an expired session (401) goes to the login, and a request refused for its CSRF
 * token is sent once more with a new one. The other errors, and those it cannot solve, go on to the caller, as do the
 * errors of the APIs of another origin.
 *
 * Place it after `errorInterceptor`, so that a request saved by its second attempt is not notified as an error.
 *
 * @example
  provideHttpClient(withInterceptors([errorInterceptor, bffInterceptor]));
 */
export const bffInterceptor: HttpInterceptorFn = (request, next) => {
  if (request.context.get(IS_USER_REQUEST)) return next(request);

  // The session belongs to the origin of the application: a 401 from another API says nothing about it
  const { href } = inject(PlatformLocation);
  if (new URL(request.url, href).origin !== new URL(href).origin) return next(request);

  const auth = inject(AUTH_SERVICE);
  const tokenExtractor = inject(HttpXsrfTokenExtractor);

  // Not awaited: the error goes on to the caller while the page leaves
  const login = () => {
    auth.login().catch((error: unknown) => console.error('Unable to log in', error));
  };

  const send = (sent: HttpRequest<unknown>): Observable<HttpEvent<unknown>> =>
    next(sent).pipe(
      catchError((error: unknown) => {
        const rethrow = throwError(() => error);

        if (!(error instanceof HttpErrorResponse)) return rethrow;

        if (error.status === 401) {
          auth.clear();
          login();
          return rethrow;
        }

        if (!isCsrfError(error) || sent.context.get(IS_CSRF_RETRY)) return rethrow;

        return from(auth.init()).pipe(
          // `true` when there is a session to retry with
          switchMap(() => [auth.isAuthenticated()]),
          catchError(() => rethrow),
          switchMap((hasSession) => {
            if (hasSession) return send(toCsrfRetry(sent, tokenExtractor.getToken()));

            login();
            return rethrow;
          })
        );
      })
    );

  return send(request);
};

function isCsrfError(error: HttpErrorResponse): boolean {
  return (
    error.status === 403 &&
    hasProperty(error.error, 'code') &&
    error.error.code === PlatformErrors.CsrfTokenInvalid
  );
}

function toCsrfRetry(request: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
  // A copy: the caller may share its context between several requests, which all have the right to a retry
  const context = new HttpContext();
  for (const key of request.context.keys()) context.set(key, request.context.get(key));
  context.set(IS_CSRF_RETRY, true);

  // Angular sets the header before this interceptor runs: the request still holds the refused token
  return request.clone({
    context,
    setHeaders: token === null ? {} : { 'X-XSRF-TOKEN': token },
  });
}
