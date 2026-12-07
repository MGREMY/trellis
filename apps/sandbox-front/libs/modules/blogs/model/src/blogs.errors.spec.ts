import { BlogsErrors } from './blogs.errors';

describe('BlogsErrors', () => {
  it('prefixes every code by the id of the module', () => {
    expect(Object.values(BlogsErrors).filter((code) => !/^blogs\.[a-z_]+$/.test(code))).toEqual([]);
  });
});
