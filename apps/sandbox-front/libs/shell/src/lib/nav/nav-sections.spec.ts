import { toSections } from './nav-sections';

describe('toSections', () => {
  it('groups the entries in the order of the sections, without the empty ones', () => {
    const users = { label: 'users', section: 'admin' };
    const blogs = { label: 'blogs', section: 'content' };
    const posts = { label: 'posts', section: 'content' };

    expect(toSections([users, blogs, posts])).toEqual([
      { id: 'content', items: [blogs, posts] },
      { id: 'admin', items: [users] },
    ]);
  });

  it('keeps the entries without a known section', () => {
    const items = [{ label: 'a' }, { label: 'b', section: 'unknown' }];

    expect(toSections(items)).toEqual([{ id: 'other', items }]);
  });
});
