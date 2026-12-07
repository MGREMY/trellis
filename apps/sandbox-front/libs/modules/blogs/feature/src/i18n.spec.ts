import { BLOGS_MODULE } from './module';

import { BlogsErrors } from '@sandbox/blogs/model';

const keys = (value: unknown, prefix: string): string[] =>
  typeof value === 'object' && value !== null
    ? Object.entries(value).flatMap(([key, child]) => keys(child, `${prefix}.${key}`))
    : [prefix];

const languages = Object.entries(BLOGS_MODULE.translations ?? {});
const load = async (file: () => Promise<object>) =>
  keys(((await file()) as { default: object }).default, BLOGS_MODULE.id).sort();

describe('translations of the module', () => {
  it.each(languages)('has the same keys in %s as in the first language', async (_, file) => {
    expect(await load(file)).toEqual(await load(languages[0][1]));
  });

  it.each(languages)('has a message in %s for every error code', async (_, file) => {
    const expected = Object.values(BlogsErrors).map((code) => code.replace('.', '.errors.'));

    expect(await load(file)).toEqual(expect.arrayContaining(expected));
  });
});
