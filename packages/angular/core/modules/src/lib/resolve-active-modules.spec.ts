import { resolveActiveModules } from './resolve-active-modules';
import { testModule } from './test-setup';

const resolve = (requires: Record<string, string[]>, enabled = Object.keys(requires)) =>
  resolveActiveModules(
    Object.entries(requires).map(([id, ids]) => testModule(id, { requires: ids })),
    new Set(enabled)
  ).map(({ id }) => id);

describe('resolveActiveModules', () => {
  let error: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    error = vi.spyOn(console, 'error').mockImplementation(() => undefined);
  });

  afterEach(() => vi.restoreAllMocks());

  it('keeps the enabled modules, in the order of their declaration', () => {
    expect(resolve({ a: [], b: [], c: [] }, ['c', 'a', 'unknown'])).toEqual(['a', 'c']);
    expect(resolve({ a: [], b: [] }, [])).toEqual([]);
  });

  it('leaves out a module whose required module is not enabled or not in the build', () => {
    expect(resolve({ posts: ['blogs'], blogs: [] }, ['posts'])).toEqual([]);
    expect(resolve({ posts: ['blogs'], users: [] }, ['posts', 'blogs', 'users'])).toEqual([
      'users',
    ]);
  });

  it('checks the required modules transitively', () => {
    const requires = { comments: ['posts'], posts: ['blogs'], blogs: [] };

    expect(resolve(requires)).toEqual(['comments', 'posts', 'blogs']);
    expect(resolve(requires, ['comments', 'posts'])).toEqual([]);
    expect(resolve(requires, ['comments', 'blogs'])).toEqual(['blogs']);
  });

  it('accepts a module required by several others', () => {
    const requires = { top: ['left', 'right'], left: ['base'], right: ['base'], base: [] };

    expect(resolve(requires)).toEqual(['top', 'left', 'right', 'base']);
    expect(resolve(requires, ['top', 'left', 'base'])).toEqual(['left', 'base']);
    expect(error).not.toHaveBeenCalled();
  });

  it('logs a cycle and leaves out its modules and those that require them', () => {
    expect(resolve({ a: ['b'], b: ['c'], c: ['a'], d: ['a'], e: [] })).toEqual(['e']);
    expect(error).toHaveBeenCalledExactlyOnceWith(expect.stringContaining('a → b → c → a'));
  });

  it('treats a module requiring itself as a cycle', () => {
    expect(resolve({ a: ['a'] })).toEqual([]);
    expect(error).toHaveBeenCalledOnce();
  });

  it('ignores the optional modules', () => {
    const blogs = testModule('blogs', { optional: ['posts'] });

    expect(resolveActiveModules([blogs], new Set(['blogs']))).toEqual([blogs]);
  });
});
