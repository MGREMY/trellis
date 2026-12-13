import { moduleRoutes } from '../routing/module-routes';
import { injectSearchProviders } from '../search/search';
import { SearchProvider } from '../search/search-provider';
import { startModules, testModule } from '../testing';

import { AUTH_SERVICE } from '@mgremy/core/auth';

import {
  ChangeDetectionStrategy,
  Component,
  inject,
  Injectable,
  OnDestroy,
  Provider,
} from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

const destroyed = vi.fn();

@Injectable()
class BlogsStore implements OnDestroy {
  ngOnDestroy() {
    destroyed();
  }
}

@Injectable()
class BlogsSearch implements SearchProvider {
  readonly label = 'blogs.search';
  readonly store = inject(BlogsStore);

  search() {
    return [];
  }
}

@Component({ template: 'blogs', changeDetection: ChangeDetectionStrategy.OnPush })
class BlogsPage {
  readonly store = inject(BlogsStore);
}

const blogsModule = (providers: () => Promise<Provider[]> = () => Promise.resolve([BlogsStore])) =>
  testModule('blogs', {
    providers,
    routes: () => Promise.resolve([{ path: '', component: BlogsPage }]),
    search: () => Promise.resolve(BlogsSearch),
  });

const loadSearch = async () =>
  (await TestBed.runInInjectionContext(injectSearchProviders).load()).map(
    ({ provider }) => provider as BlogsSearch
  );

describe('the services of a module', () => {
  beforeEach(() => vi.clearAllMocks());
  afterEach(() => vi.restoreAllMocks());

  it('are loaded at their first use and shared by the pages and the search of the module', async () => {
    const providers = vi.fn(() => Promise.resolve([BlogsStore]));
    await startModules({
      modules: [blogsModule(providers)],
      providers: [provideRouter([moduleRoutes()])],
    });

    expect(providers).not.toHaveBeenCalled();

    const harness = await RouterTestingHarness.create();
    const page = await harness.navigateByUrl('/blogs', BlogsPage);
    const [search] = await loadSearch();

    expect(search.store).toBe(page.store);
    expect(providers).toHaveBeenCalledOnce();
  });

  it('are destroyed with the session, and created again for the next one', async () => {
    const { answer } = await startModules({ modules: [blogsModule()] });
    const auth = TestBed.inject(AUTH_SERVICE);
    const [first] = await loadSearch();

    await auth.logout();
    TestBed.tick();

    expect(destroyed).toHaveBeenCalledOnce();

    await auth.login();
    TestBed.tick();
    const loading = loadSearch();
    await answer();
    const [second] = await loading;

    expect(second.store).toBeInstanceOf(BlogsStore);
    expect(second.store).not.toBe(first.store);
  });

  it('are loaded again after a failure', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const providers = vi
      .fn<() => Promise<Provider[]>>()
      .mockRejectedValueOnce(new Error('offline'))
      .mockResolvedValue([BlogsStore]);
    await startModules({ modules: [blogsModule(providers)] });

    expect(await loadSearch()).toEqual([]);
    expect((await loadSearch())[0].store).toBeInstanceOf(BlogsStore);
  });
});
