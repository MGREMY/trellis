import { AppModule } from '../registry/app-module';
import { startModules, testModule } from '../testing';
import { injectCurrentModule } from './current-module';
import { moduleActiveGuard, moduleRoutes } from './module-routes';

import { authenticatedGuard } from '@mgremy/core/auth';

import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, RouterOutlet } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

@Component({
  imports: [RouterOutlet],
  template: '<router-outlet />',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class Layout {}

@Component({ template: 'home', changeDetection: ChangeDetectionStrategy.OnPush })
class Home {}

@Component({ template: 'page', changeDetection: ChangeDetectionStrategy.OnPush })
class Page {}

@Component({ template: 'forbidden', changeDetection: ChangeDetectionStrategy.OnPush })
class Forbidden {}

@Component({ template: 'not found', changeDetection: ChangeDetectionStrategy.OnPush })
class NotFound {}

const routes = () =>
  vi.fn(() =>
    Promise.resolve([
      { path: '', component: Page },
      { path: 'extra', canMatch: [moduleActiveGuard('posts')], component: Page },
    ])
  );

async function setup(options: {
  enabled: string[];
  permissions?: string[] | null;
  withAuth?: boolean;
}) {
  const blogs = testModule('blogs', { routes: routes() });
  const posts = testModule('posts', {
    routes: routes(),
    requirement: { permissions: 'posts:read' },
  });

  await startModules({
    ...options,
    modules: [blogs, posts],
    providers: [
      provideRouter([
        { path: 'forbidden', component: Forbidden },
        {
          path: '',
          canMatch: options.withAuth === false ? [] : [authenticatedGuard],
          component: Layout,
          children: [
            { path: '', pathMatch: 'full', component: Home },
            moduleRoutes(),
            { path: '**', component: NotFound },
          ],
        },
      ]),
    ],
  });

  const harness = await RouterTestingHarness.create();
  const current = TestBed.runInInjectionContext(injectCurrentModule);

  return {
    blogs,
    posts,
    current: (): AppModule | undefined => current(),
    open: async (url: string) => {
      await harness.navigateByUrl(url);
      await harness.fixture.whenStable();
      return harness.fixture.nativeElement.textContent.trim();
    },
  };
}

describe('moduleRoutes', () => {
  afterEach(() => vi.restoreAllMocks());

  it('mounts an active module under its id and loads it once', async () => {
    const { open, blogs } = await setup({ enabled: ['blogs'] });

    expect(await open('/')).toBe('home');
    expect(blogs.routes).not.toHaveBeenCalled();

    expect(await open('/blogs')).toBe('page');
    expect(await open('/')).toBe('home');
    expect(await open('/blogs')).toBe('page');
    expect(blogs.routes).toHaveBeenCalledOnce();
  });

  it('shows the 404 page for an inactive module, without loading it', async () => {
    const { open, blogs } = await setup({ enabled: [] });

    expect(await open('/blogs')).toBe('not found');
    expect(TestBed.inject(Location).path()).toBe('/blogs');
    expect(blogs.routes).not.toHaveBeenCalled();
  });

  it('shows the forbidden page to a user who lacks the requirement, without loading the module', async () => {
    const { open, posts } = await setup({ enabled: ['posts'], permissions: [] });

    expect(await open('/posts')).toBe('forbidden');
    expect(posts.routes).not.toHaveBeenCalled();
  });

  it('lets in a user who meets the requirement', async () => {
    const { open } = await setup({ enabled: ['posts'], permissions: ['posts:read'] });

    expect(await open('/posts')).toBe('page');
  });

  it('shows the 404 page for a module both inactive and forbidden', async () => {
    const { open, posts } = await setup({ enabled: ['blogs'], permissions: [] });

    expect(await open('/posts')).toBe('not found');
    expect(posts.routes).not.toHaveBeenCalled();
  });

  it('never opens a module having a requirement when the authorization is not provided', async () => {
    const { open, posts } = await setup({ enabled: ['posts'], withAuth: false });

    await expect(open('/posts')).rejects.toThrow(/AUTH/);
    expect(posts.routes).not.toHaveBeenCalled();
  });
});

describe('moduleActiveGuard', () => {
  it.each([
    { enabled: ['blogs'], page: 'not found' },
    { enabled: ['blogs', 'posts'], page: 'page' },
  ])('matches a route of another module when $enabled are active: $page', async (row) => {
    const { open } = await setup(row);

    expect(await open('/blogs/extra')).toBe(row.page);
  });
});

describe('injectCurrentModule', () => {
  it('follows the first segment of the url, for the active modules', async () => {
    const { open, current, blogs } = await setup({ enabled: ['blogs'] });

    expect(current()).toBeUndefined();

    await open('/blogs?page=2');
    expect(current()).toBe(blogs);

    await open('/');
    expect(current()).toBeUndefined();

    await open('/posts');
    expect(current()).toBeUndefined();
  });
});
