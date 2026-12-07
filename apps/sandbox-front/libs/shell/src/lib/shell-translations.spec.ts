import { shellTranslations } from './shell-translations';

import { PlatformErrors } from '@mgremy/core/models';

const keys = (value: unknown, prefix = ''): string[] =>
  typeof value === 'object' && value !== null
    ? Object.entries(value).flatMap(([key, child]) => keys(child, `${prefix}.${key}`))
    : [prefix.slice(1)];
const load = async (lang: string) => keys(await shellTranslations(lang)).sort();

describe('shellTranslations', () => {
  it('has the same keys in every language', async () => {
    expect(await load('fr-FR')).toEqual(await load('en-US'));
  });

  it('has a message for every code of the platform', async () => {
    const expected = Object.values(PlatformErrors).map((code) => `errors.${code}`);

    expect(await load('en-US')).toEqual(expect.arrayContaining(expected));
  });

  it('has the messages of the errors without a known code', async () => {
    const expected = ['offline', 'forbidden', 'conflict', 'server', 'unknown'];

    expect(await load('en-US')).toEqual(
      expect.arrayContaining(expected.map((key) => `errors.${key}`))
    );
  });
});
