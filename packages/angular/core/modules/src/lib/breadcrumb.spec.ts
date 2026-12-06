import { BreadcrumbResolver, injectBreadcrumb } from './breadcrumb';
import { deferred, nextTask } from './test-setup';

import { ChangeDetectionStrategy, Component, inject, InjectionToken } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, RouterOutlet, Routes } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';

@Component({
  imports: [RouterOutlet],
  template: '<router-outlet />',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class Page {}

const NAME = new InjectionToken<string>('NAME');

async function setup(routes: Routes) {
  TestBed.configureTestingModule({ providers: [provideRouter(routes)] });

  const harness = await RouterTestingHarness.create();
  const breadcrumb = TestBed.runInInjectionContext(injectBreadcrumb);

  return {
    breadcrumb,
    labels: () => breadcrumb().map(({ label }) => label),
    open: async (url: string) => {
      await harness.navigateByUrl(url);
      await nextTask();
    },
  };
}

describe('injectBreadcrumb', () => {
  afterEach(() => vi.restoreAllMocks());

  it('gives the labels and the urls from the root to the page, without the inherited data', async () => {
    const { breadcrumb, open } = await setup([
      {
        path: '',
        component: Page,
        data: { breadcrumb: 'home' },
        children: [
          {
            path: 'users',
            data: { breadcrumb: 'users.title' },
            children: [
              { path: '', pathMatch: 'full', component: Page },
              {
                path: ':id',
                component: Page,
                data: { breadcrumb: (route) => `User ${route.params['id']}` } satisfies {
                  breadcrumb: BreadcrumbResolver;
                },
                children: [{ path: 'roles/all', component: Page, data: { breadcrumb: 'roles' } }],
              },
            ],
          },
        ],
      },
    ]);

    expect(breadcrumb()).toEqual([]);

    await open('/users');
    expect(breadcrumb()).toEqual([
      { label: 'home', url: '/' },
      { label: 'users.title', url: '/users' },
    ]);

    await open('/users/a%20b/roles/all?page=2#top');
    expect(breadcrumb()).toEqual([
      { label: 'home', url: '/' },
      { label: 'users.title', url: '/users' },
      { label: 'User a b', url: '/users/a%20b' },
      { label: 'roles', url: '/users/a%20b/roles/all' },
    ]);
  });

  it('runs the resolvers with the providers of their route, with or without component', async () => {
    const resolver: BreadcrumbResolver = () => of(inject(NAME));
    const { labels, open } = await setup([
      {
        path: 'users',
        providers: [{ provide: NAME, useValue: 'outer' }],
        data: { breadcrumb: resolver },
        children: [
          {
            path: 'detail',
            component: Page,
            providers: [{ provide: NAME, useValue: 'inner' }],
            data: { breadcrumb: resolver },
          },
        ],
      },
    ]);

    await open('/users/detail');

    expect(labels()).toEqual(['outer', 'inner']);
  });

  it('shows the label of a page once it is known, and ignores the one of a page that was left', async () => {
    const names: Record<string, ReturnType<typeof deferred<string>>> = {
      1: deferred(),
      2: deferred(),
    };
    const { breadcrumb, labels, open } = await setup([
      {
        path: 'users',
        data: { breadcrumb: 'users' },
        children: [
          {
            path: ':id',
            component: Page,
            data: {
              breadcrumb: ((route) => names[route.params['id']].promise) as BreadcrumbResolver,
            },
          },
        ],
      },
    ]);

    await open('/users/1');
    expect(labels()).toEqual(['users']);

    await open('/users/2');
    names[2].resolve('Joe');
    await nextTask();
    names[1].resolve('Jane');
    await nextTask();

    expect(breadcrumb()).toEqual([
      { label: 'users', url: '/users' },
      { label: 'Joe', url: '/users/2' },
    ]);
  });

  it('keeps the label of a page while it is resolved again', async () => {
    const renamed = deferred<string>();
    const resolver = vi
      .fn<BreadcrumbResolver>()
      .mockReturnValueOnce('Jane')
      .mockReturnValueOnce(renamed.promise);
    const { labels, open } = await setup([
      { path: ':id', component: Page, data: { breadcrumb: resolver } },
    ]);

    await open('/1');
    await open('/1?tab=roles');
    expect(resolver).toHaveBeenCalledTimes(2);
    expect(labels()).toEqual(['Jane']);

    renamed.resolve('Janet');
    await nextTask();
    expect(labels()).toEqual(['Janet']);
  });

  it('logs and skips the resolvers that fail', async () => {
    const error = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const thrown: BreadcrumbResolver = () => {
      throw new Error('sync');
    };
    const rejected: BreadcrumbResolver = () => Promise.reject(new Error('async'));
    const { labels, open } = await setup([
      {
        path: 'a',
        data: { breadcrumb: thrown },
        children: [
          {
            path: 'b',
            data: { breadcrumb: rejected },
            children: [{ path: 'c', component: Page, data: { breadcrumb: 'c' } }],
          },
        ],
      },
    ]);

    await open('/a/b/c');

    expect(labels()).toEqual(['c']);
    expect(error).toHaveBeenCalledTimes(2);
  });
});
