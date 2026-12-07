import * as z from 'zod';

/**
 * Schema of an RFC 9457 problem. Every member is optional and the extension members are kept: extend it with those of
 * your API.
 *
 * @example
  export const ZApiProblem = ZProblemDetails.extend({ code: z.string().optional() });
 */
export const ZProblemDetails = z.looseObject({
  type: z.string().optional(),
  title: z.string().nullish(),
  status: z.number().nullish(),
  detail: z.string().nullish(),
  instance: z.string().nullish(),
});

/** An RFC 9457 problem, with its extension members. */
export type ProblemDetails = z.output<typeof ZProblemDetails>;

/** Error codes shared by every module of the back. The codes of a module are prefixed by its id (`blogs.not_found`). */
export const PlatformErrors = {
  NotFound: 'not_found',
  NotEmpty: 'not_empty',
  ValidationFailed: 'validation_failed',
  InvalidPaginationRequest: 'invalid_pagination_request',
  ConcurrencyConflict: 'concurrency_conflict',
  ServiceUnavailable: 'service_unavailable',
  CsrfTokenInvalid: 'csrf_token_invalid',
} as const;
