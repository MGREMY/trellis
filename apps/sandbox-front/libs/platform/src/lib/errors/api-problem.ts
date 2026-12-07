import { ZProblemDetails } from '@mgremy/core/models';

import * as z from 'zod';

const ZErrorParams = z.record(z.string(), z.union([z.string(), z.number(), z.boolean(), z.null()]));

/** Schema of one invalid field of a request */
export const ZFieldError = z.object({
  /** JSON pointer of the field in the body of the request (`/name`) */
  pointer: z.string(),
  code: z.string(),
  params: ZErrorParams.nullish(),
});

/** One invalid field of a request */
export type FieldError = z.output<typeof ZFieldError>;

/** Schema of the errors of the API: RFC 9457 problems with a stable code, never a text to display */
export const ZApiProblem = ZProblemDetails.extend({
  /** Code of the platform (`not_found`) or of a module (`blogs.not_found`) */
  code: z.string().nullish(),
  params: ZErrorParams.nullish(),
  errors: z.array(ZFieldError).nullish(),
  traceId: z.string().nullish(),
});

/** An error of the API */
export type ApiProblem = z.output<typeof ZApiProblem>;

/** What the error handlers receive: a problem, or `offline` when the server cannot be reached */
export type ApiError = ApiProblem | { kind: 'offline' };
