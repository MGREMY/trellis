import { startModules, testModule } from '../testing';
import { injectNav } from './nav';
import { NavItem } from './nav-item';

import { AUTH_SERVICE } from '@mgremy/core/auth';

import { TestBed } from '@angular/core/testing';

const read = { permissions: 'read' };
const write = { permissions: 'write' };

type Tree = (string | [string, Tree])[];

const toTree = (items: readonly NavItem[]): Tree =>
  items.map((item) => (item.children ? [item.label, toTree(item.children)] : item.label));

const nav = () => toTree(TestBed.runInInjectionContext(injectNav)());

describe('injectNav', () => {
  afterEach(() => vi.restoreAllMocks());

  it('gathers the entries of the active modules only', async () => {
    await startModules({
      modules: [
        testModule('blogs', { nav: [{ label: 'blogs', path: 'blogs', section: 'content' }] }),
        testModule('posts', { nav: [{ label: 'posts', path: 'posts' }] }),
        testModule('silent'),
      ],
      enabled: ['blogs', 'silent'],
    });

    expect(TestBed.runInInjectionContext(injectNav)()).toEqual([
      { label: 'blogs', path: 'blogs', section: 'content' },
    ]);
  });

  it('sorts each level by order, those without any being last in the order of declaration', async () => {
    await startModules({
      modules: [
        testModule('a', {
          nav: [
            { label: 'a1', path: 'a1' },
            {
              label: 'a2',
              order: 20,
              children: [
                { label: 'a21', path: 'a21', order: 2 },
                { label: 'a22', path: 'a22', order: 1 },
              ],
            },
          ],
        }),
        testModule('b', {
          nav: [
            { label: 'b1', path: 'b1' },
            { label: 'b2', path: 'b2', order: 20 },
            { label: 'b3', path: 'b3', order: 0 },
          ],
        }),
      ],
    });

    expect(nav()).toEqual(['b3', ['a2', ['a22', 'a21']], 'b2', 'a1', 'b1']);
  });

  const guarded = testModule('users', {
    requirement: read,
    nav: [
      { label: 'list', path: 'users' },
      { label: 'invite', path: 'users/invite', requirement: write },
      { label: 'group', requirement: write, children: [{ label: 'child', path: 'c' }] },
      { label: 'relaxed', path: 'users/relaxed', requirement: () => true },
    ],
  });

  it.each([
    { permissions: [], visible: [] },
    { permissions: ['write'], visible: [] },
    { permissions: ['read'], visible: ['list', 'relaxed'] },
    {
      permissions: ['read', 'write'],
      visible: ['list', 'invite', ['group', ['child']], 'relaxed'],
    },
  ])(
    'adds the requirements of the module and of the parents ($permissions)',
    async ({ permissions, visible }) => {
      await startModules({ modules: [guarded], permissions });

      expect(nav()).toEqual(visible);
    }
  );

  it('removes the groups left empty, at every level, but not an entry having its own page', async () => {
    const hidden = { label: 'hidden', path: 'hidden', requirement: write };

    await startModules({
      modules: [
        testModule('users', {
          nav: [
            { label: 'nested', children: [{ label: 'group', children: [hidden] }] },
            { label: 'never filled' },
            { label: 'page', path: 'page', children: [hidden] },
          ],
        }),
      ],
    });

    expect(nav()).toEqual([['page', []]]);
  });

  it('follows the session', async () => {
    await startModules({ modules: [guarded], permissions: ['read'] });
    const items = TestBed.runInInjectionContext(injectNav);

    expect(items()).toHaveLength(2);
    await TestBed.inject(AUTH_SERVICE).logout();
    expect(items()).toEqual([]);
  });

  it('denies every requirement and logs it once when the authorization is not provided', async () => {
    const error = vi.spyOn(console, 'error').mockImplementation(() => undefined);

    await startModules({
      modules: [
        guarded,
        testModule('blogs', {
          nav: [
            { label: 'blogs', path: 'blogs' },
            { label: 'drafts', path: 'drafts', requirement: write },
          ],
        }),
      ],
      withAuth: false,
    });

    expect(nav()).toEqual(['blogs']);
    expect(error).toHaveBeenCalledExactlyOnceWith(
      expect.stringContaining('provideAuthorization() is missing')
    );
  });
});
