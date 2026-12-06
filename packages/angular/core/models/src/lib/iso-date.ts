import * as z from 'zod';

/**
 * Codec between the ISO 8601 dates of the API (a .NET `DateTimeOffset`, with its offset) and `Date`: a response is
 * decoded to a `Date`, `z.encode()` gives back the string to send.
 *
 * @example
  const ZPost = z.object({ publishedAt: isoDate.nullable() });

  ZPost.parse({ publishedAt: '2026-12-06T10:00:00+01:00' }); // { publishedAt: Date }
 */
export const isoDate = z.codec(z.iso.datetime({ offset: true }), z.date(), {
  decode: (value) => new Date(value),
  encode: (value) => value.toISOString(),
});
