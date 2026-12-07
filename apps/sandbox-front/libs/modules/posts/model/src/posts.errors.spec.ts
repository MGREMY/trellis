import { PostsErrors } from './posts.errors';

describe('PostsErrors', () => {
  it('prefixes every code by the id of the module', () => {
    expect(Object.values(PostsErrors).filter((code) => !/^posts\.[a-z_]+$/.test(code))).toEqual([]);
  });
});
