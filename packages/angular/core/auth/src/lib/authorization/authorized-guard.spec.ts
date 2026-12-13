import { AuthClient } from '../authentication/auth-service';
import { createAuth } from '../authentication/create-auth';
import { authorizedGuard } from './authorized-guard';
import { createAuthorization } from './create-authorization';

import { APP_BASE_HREF, Location } from '@angular/common';
import { MOCK_PLATFORM_LOCATION_CONFIG } from '@angular/common/testing';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

@Component({ template: 'home', changeDetection: ChangeDetectionStrategy.OnPush })
class Home {}

@Component({ template: 'blogs', changeDetection: ChangeDetectionStrategy.OnPush })
class Blogs {}

@Component({ template: 'forbidden', changeDetection: ChangeDetectionStrategy.OnPush })
class Forbidden {}

@Component({ template: 'not found', changeDetection: ChangeDetectionStrategy.OnPush })
class NotFound {}

interface Options {
  /** Permissions of the user; anonymous when not set */
  permissions?: string[];
  /** Permissions of the user who signs in; the login leaves the page when not set */
  afterLogin?: string[] | 'abandoned';
  redirectTo?: string | string[];
  forbiddenUrl?: string;
}

async function setup({ permissions, afterLogin, redirectTo, forbiddenUrl }: Options) {
  let session = permissions;
  const login = vi.fn<AuthClient['login']>(() => {
    if (afterLogin === undefined) return new Promise<void>(() => undefined);
    if (afterLogin !== 'abandoned') session = afterLogin;
    return undefined;
  });
  const client: AuthClient = {
    loadUser: () => session && { name: 'Jane' },
    login,
    logout: () => undefined,
  };
  const auth = createAuth({ client: () => client });
  const loadBlogs = vi.fn(() => Blogs);

  TestBed.configureTestingModule({
    providers: [
      auth.provideAuth(),
      createAuthorization(auth, {
        permissions: () => Promise.resolve(session ?? []),
        forbiddenUrl,
      }).provideAuthorization(),
      provideRouter([
        { path: '', pathMatch: 'full', component: Home },
        {
          path: 'blogs',
          canMatch: [authorizedGuard({ permissions: 'blogs:read' }, { redirectTo })],
          loadComponent: loadBlogs,
        },
        { path: 'forbidden', component: Forbidden },
        { path: '**', component: NotFound },
      ]),
      { provide: APP_BASE_HREF, useValue: '/app/' },
      // The browser opens the page directly
      {
        provide: MOCK_PLATFORM_LOCATION_CONFIG,
        useValue: { startUrl: 'http://localhost/app/blogs?page=2', appBaseHref: '/app/' },
      },
    ],
  });

  const harness = await RouterTestingHarness.create();
  TestBed.inject(Router).initialNavigation();
  await new Promise((resolve) => setTimeout(resolve, 20));
  TestBed.tick();

  return {
    login,
    loadBlogs,
    harness,
    text: () => harness.routeNativeElement?.textContent,
    browserUrl: () => TestBed.inject(Location).path(true),
  };
}

describe('authorizedGuard', () => {
  it('lets an authorized user in', async () => {
    const { login, text, browserUrl } = await setup({ permissions: ['blogs:read'] });

    expect(text()).toBe('blogs');
    expect(browserUrl()).toBe('/blogs?page=2');
    expect(login).not.toHaveBeenCalled();
  });

  it('shows the forbidden page without changing the url nor loading the route', async () => {
    const { loadBlogs, login, text, browserUrl } = await setup({ permissions: [] });

    expect(text()).toBe('forbidden');
    expect(browserUrl()).toBe('/blogs?page=2');
    expect(loadBlogs).not.toHaveBeenCalled();
    expect(login).not.toHaveBeenCalled();
  });

  it('keeps the requested url after a navigation in the application, so that a reload retries', async () => {
    const { text, browserUrl } = await setup({ permissions: [] });
    const router = TestBed.inject(Router);

    await router.navigateByUrl('/');
    expect(browserUrl()).toBe('');

    await router.navigateByUrl('/blogs?page=3');
    TestBed.tick();

    expect(text()).toBe('forbidden');
    expect(browserUrl()).toBe('/blogs?page=3');
  });

  it('uses the forbiddenUrl of the application', async () => {
    const { text, browserUrl } = await setup({ permissions: [], forbiddenUrl: '/denied' });

    expect(text()).toBe('not found');
    expect(TestBed.inject(Router).url).toBe('/denied');
    expect(browserUrl()).toBe('/blogs?page=2');
  });

  it.each(['/', ['/']])('prefers its own redirectTo (%o)', async (redirectTo) => {
    const { text, browserUrl } = await setup({ permissions: [], redirectTo });

    expect(text()).toBe('home');
    expect(browserUrl()).toBe('/blogs?page=2');
  });

  it('sends an anonymous user to the login with the requested url, and shows no page', async () => {
    const { loadBlogs, login, text, browserUrl } = await setup({});

    expect(login).toHaveBeenCalledExactlyOnceWith('/app/blogs?page=2');
    expect(text()).toBeUndefined();
    expect(browserUrl()).toBe('/blogs?page=2');
    expect(loadBlogs).not.toHaveBeenCalled();
  });

  it.each([
    { afterLogin: ['blogs:read'], page: 'blogs' },
    { afterLogin: [], page: 'forbidden' },
    { afterLogin: 'abandoned' as const, page: 'not found' },
  ])(
    'checks again after a login that stays on the page ($afterLogin: $page)',
    async ({ afterLogin, page }) => {
      const { login, text } = await setup({ afterLogin });

      expect(login).toHaveBeenCalledOnce();
      expect(text()).toBe(page);
    }
  );
});
