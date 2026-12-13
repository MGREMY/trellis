import * as z from 'zod';

/**
 * Schema of an RFC 9457 problem. Every member is optional and the extension members are kept: extend it with those of
 * your API.
 *
 * @example
  export const ApiProblemSchema = ProblemDetailsSchema.extend({ code: z.string().optional() });
 */
export const ProblemDetailsSchema = z.looseObject({
  type: z.string().optional(),
  title: z.string().nullish(),
  status: z.number().nullish(),
  detail: z.string().nullish(),
  instance: z.string().nullish(),
});

/** An RFC 9457 problem, with its extension members. */
export type ProblemDetails = z.output<typeof ProblemDetailsSchema>;

/**
 * Error codes shared by every module of the back (`PlatformConstants.Errors` of `MGremy.Platform.Abstractions`), and
 * the one of the BFF. The codes of a module are prefixed by its id (`blogs.not_found`).
 */
export const PlatformErrors = {
  /** The request body failed validation; the details list each failing property */
  ValidationFailed: 'validation_failed',
  /** The resource was modified by someone else since it was read */
  ConcurrencyConflict: 'concurrency_conflict',
  /** A module or service that is part of the application cannot be reached */
  ServiceUnavailable: 'service_unavailable',
  /** The requested resource does not exist */
  NotFound: 'not_found',
  /** A validation failure without a more specific code */
  Invalid: 'invalid',
  /** A required value is missing or empty */
  Required: 'required',
  /** A value is not one of the accepted values */
  InvalidValue: 'invalid_value',
  /** A value must be greater than a limit */
  GreaterThan: 'greater_than',
  /** A value must be greater than or equal to a limit */
  GreaterThanOrEqual: 'greater_than_or_equal',
  /** A value must be less than a limit */
  LessThan: 'less_than',
  /** A value must be less than or equal to a limit */
  LessThanOrEqual: 'less_than_or_equal',
  /** A value must be within an inclusive range */
  Between: 'between',
  /** A value must be within an exclusive range */
  BetweenExclusive: 'between_exclusive',
  /** A text is shorter than the minimum length */
  MinLength: 'min_length',
  /** A text is longer than the maximum length */
  MaxLength: 'max_length',
  /** A text does not have the expected length */
  Length: 'length',
  /** A text is not a valid email address */
  InvalidEmail: 'invalid_email',
  /** A text does not match the expected format */
  InvalidFormat: 'invalid_format',
  /** The CSRF token of the request was refused by the BFF: `bffInterceptor` sends it again with a new one */
  CsrfTokenInvalid: 'csrf_token_invalid',
} as const;
