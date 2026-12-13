import { startModules, testModule } from '../testing';
import { injectSearchProviders } from './search';
import { SearchProvider } from './search-provider';

import { Requirement } from '@mgremy/core/auth';

import { Injectable } from '@angular/core';
import { TestBed } from '@angular/core/testing';

const created = vi.fn();

@Injectable()
class BlogsProvider implements SearchProvider {
  readonly label = 'blogs.search';

  constructor() {
    created();
  }

  search(query: string) {
    return [{ title: query, link: '/blogs' }];
  }
}

@Injectable()
class StrictProvider extends BlogsProvider {
  readonly requirement: Requirement = { permissions: 'strict' };
}

@Injectable()
class RelaxedProvider extends BlogsProvider {
  readonly requirement: Requirement = () => true;
}

const inject = () => TestBed.runInInjectionContext(injectSearchProviders);
const loadIds = async () => (await inject().load()).map(({ module }) => module.id);

describe('injectSearchProviders', () => {
  beforeEach(() => vi.clearAllMocks());
  afterEach(() => vi.restoreAllMocks());

  it('tells which modules can be searched without loading anything, then creates each provider once', async () => {
    const load = vi.fn(() => Promise.resolve(BlogsProvider));
    await startModules({
      modules: [
        testModule('blogs', { search: load }),
        testModule('off', { search: load }),
        testModule('silent'),
      ],
      enabled: ['blogs', 'silent'],
    });

    expect(inject().available()).toEqual(['blogs']);
    expect(load).not.toHaveBeenCalled();

    const [first, second] = await Promise.all([inject().load(), inject().load()]);

    expect(first.map(({ module }) => module.id)).toEqual(['blogs']);
    expect(first[0].provider).toBeInstanceOf(BlogsProvider);
    expect(second[0].provider).toBe(first[0].provider);
    expect(load).toHaveBeenCalledOnce();
    expect(created).toHaveBeenCalledOnce();
  });

  it.each([
    { permissions: [], available: ['free'], loaded: [] },
    { permissions: ['read'], available: ['guarded', 'free'], loaded: ['guarded'] },
    { permissions: ['strict'], available: ['free'], loaded: ['free'] },
  ])(
    'adds the requirement of the provider to the one of the module ($permissions)',
    async ({ permissions, available, loaded }) => {
      const loadGuarded = vi.fn(() => Promise.resolve(RelaxedProvider));
      await startModules({
        modules: [
          testModule('guarded', { requirement: { permissions: 'read' }, search: loadGuarded }),
          testModule('free', { search: () => Promise.resolve(StrictProvider) }),
        ],
        permissions,
      });

      expect(inject().available()).toEqual(available);
      expect(await loadIds()).toEqual(loaded);
      expect(loadGuarded).toHaveBeenCalledTimes(available.includes('guarded') ? 1 : 0);
    }
  );

  it('logs a provider that cannot be loaded, keeps the others and tries again at the next load', async () => {
    const error = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    await startModules({
      modules: [
        testModule('broken', {
          search: vi
            .fn(() => Promise.resolve(BlogsProvider))
            .mockRejectedValueOnce(new Error('offline')),
        }),
        testModule('blogs', { search: () => Promise.resolve(BlogsProvider) }),
      ],
    });

    expect(await loadIds()).toEqual(['blogs']);
    expect(error).toHaveBeenCalledOnce();
    expect(await loadIds()).toEqual(['broken', 'blogs']);
  });
});
