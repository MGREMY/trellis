import { map, pipe } from 'rxjs';
import * as z from 'zod';

/**
 * Validates the values of a stream against a schema, typically an API response.
 *
 * @param schema - Schema of the expected value
 * @returns An operator emitting the parsed value; a mismatch errors the stream with a `ZodError`
 *
 * @example
  http.get('/api/users/me').pipe(zParse(UserSchema));
 */
export function zParse<T extends z.ZodType>(schema: T) {
  return pipe(map((data: unknown): z.infer<T> => schema.parse(data)));
}
