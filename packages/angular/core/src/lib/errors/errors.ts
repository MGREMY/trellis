import { MaybeAsync, toPromise } from '@mgremy/core/utils';

import {
  HttpContext,
  HttpContextToken,
  HttpErrorResponse,
  HttpInterceptorFn,
} from '@angular/common/http';
import {
  EnvironmentInjector,
  inject,
  InjectionToken,
  Provider,
  runInInjectionContext,
} from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';

/**
 * Reacts to the error of a request, before the application-wide notification.
 *
 * @returns `'handled'` to stop the chain (the notification is skipped), anything else to go on
 */
export type ApiErrorHandler<TError = unknown> = (
  error: TError | undefined,
  response: HttpErrorResponse
) => MaybeAsync<'handled' | void | undefined>;

/** Options of `createErrorHandling`. */
export interface CreateErrorHandlingOptions<TError> {
  /** Builds the application error from the response */
  parse: (response: HttpErrorResponse) => TError;
  /** Tells the user, for example with a toast. Runs in an injection context */
  notify: (error: TError | undefined, response: HttpErrorResponse) => MaybeAsync<void>;
}

const ON_API_ERROR = new HttpContextToken<ApiErrorHandler<never> | undefined>(() => undefined);
const ERROR_HANDLING = new InjectionToken<CreateErrorHandlingOptions<unknown>>('ERROR_HANDLING');

/**
 * Gives a request the handler of its errors.
 *
 * @param handler - Runs before the notification, see `ApiErrorHandler`. Optional, so that a data-access can pass on
 *   the `onError` it receives, given or not
 * @returns The context to pass to the request
 *
 * @example
  http.get('/users', { context: onApiError(usersErrorHandler()) });
 */
export function onApiError<TError>(handler?: ApiErrorHandler<TError>): HttpContext {
  return new HttpContext().set(ON_API_ERROR, handler as ApiErrorHandler<never> | undefined);
}

/**
 * Creates the application-wide handling of the HTTP errors.
 *
 * `parse` turns the response into the error type of the application; the handler of the request then runs and,
 * unless it returned `'handled'`, `notify` runs in an injection context. A `parse`, handler or `notify` that fails
 * is logged and never replaces the HTTP error; when `parse` fails, the handler and `notify` receive `undefined`.
 *
 * @param options - How to parse an error and how to tell the user
 * @returns `provideErrorHandling`, to be provided together with `errorInterceptor`
 *
 * @example
  export const { provideErrorHandling } = createErrorHandling({
    parse: (response) => ApiProblemSchema.safeParse(response.error).data,
    notify: (error) => inject(Toast).error(error?.title),
  });
 */
export function createErrorHandling<TError>(options: CreateErrorHandlingOptions<TError>): {
  /** Provides the handling for `errorInterceptor`. */
  provideErrorHandling: () => Provider;
} {
  return {
    provideErrorHandling: () => ({
      provide: ERROR_HANDLING,
      useValue: options as CreateErrorHandlingOptions<unknown>,
    }),
  };
}

/**
 * Interceptor running the handling of `createErrorHandling` on every failed request. The error is always rethrown,
 * the very same instance, once the handler of the request is done. Requires `provideErrorHandling()`.
 */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const handling = inject(ERROR_HANDLING);
  const injector = inject(EnvironmentInjector);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) return throwError(() => error);

      return from(handleError(handling, injector, request.context.get(ON_API_ERROR), error)).pipe(
        switchMap(() => throwError(() => error))
      );
    })
  );
};

/**
 * Tells whether an error carries the given code.
 *
 * @param error - Any value, typically the parsed error
 * @param code - The code, compared as a whole string
 * @returns Whether `error` has this `code`
 */
export function hasErrorCode<TCode extends string>(
  error: unknown,
  code: TCode
): error is { code: TCode } {
  return typeof error === 'object' && error !== null && 'code' in error && error.code === code;
}

async function handleError(
  handling: CreateErrorHandlingOptions<unknown>,
  injector: EnvironmentInjector,
  handler: ApiErrorHandler<never> | undefined,
  response: HttpErrorResponse
): Promise<void> {
  let parsed: unknown;
  try {
    parsed = handling.parse(response);
  } catch (error) {
    // The chain goes on without the parsed error: the user must still be told that the request failed
    console.error('The error of a request could not be parsed', error);
  }

  try {
    if ((await toPromise(handler?.(parsed as never, response))) === 'handled') return;
  } catch (error) {
    console.error('The error handler of a request failed', error);
  }

  // Not awaited: a notification staying on screen must not hold the error back
  void notify(handling, injector, parsed, response);
}

async function notify(
  handling: CreateErrorHandlingOptions<unknown>,
  injector: EnvironmentInjector,
  parsed: unknown,
  response: HttpErrorResponse
): Promise<void> {
  try {
    await toPromise(runInInjectionContext(injector, () => handling.notify(parsed, response)));
  } catch (error) {
    console.error('The notification of a request error failed', error);
  }
}
