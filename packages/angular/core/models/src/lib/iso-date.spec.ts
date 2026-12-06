import { isoDate } from './iso-date';

import * as z from 'zod';

describe('isoDate', () => {
  it('decodes a date with its offset', () => {
    expect(isoDate.parse('2026-12-06T10:00:00.1234567+01:00')).toEqual(
      new Date('2026-12-06T09:00:00.123Z')
    );
  });

  it('encodes a date to ISO 8601', () => {
    expect(z.encode(isoDate, new Date('2026-12-06T09:00:00Z'))).toBe('2026-12-06T09:00:00.000Z');
  });

  it.each([null, '', '2026-12-06', 0])('rejects %s instead of guessing a date', (value) => {
    expect(isoDate.safeParse(value).success).toBe(false);
  });
});
