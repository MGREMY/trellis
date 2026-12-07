import { anonymousGuard, authenticatedGuard, AuthGuardFn } from './auth-guards';
import { AuthClient } from './auth-service';
import { createAuth } from './create-auth';

import { APP_BASE_HREF, Location } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ChangeDetectionStrategy, Component, DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, Routes } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

@Component({ template: 'home', changeDetection: ChangeDetectionStrategy.OnPush })
class Home {}

@Component({ template: 'private', changeDetection: ChangeDetectionStrategy.OnPush })
class Private {}

@Component({ template: 'not found', changeDetection: ChangeDetectionStrategy.OnPush })
class NotFound {}

const jane = { sub: '1', name: 'Jane', email: null, logoutUrl: '/bff/logout' };

/** The real document, except its location: it records where the browser is sent */
function documentAt(location: { href: string }): Document {
  return new Proxy(document, {
    get: (target, key) => {
      if (key === 'location') return location;
      const value: unknown = Reflect.get(target, key, target);
      return typeof value === 'function' ? value.bind(target) : value;
    },
  });
}

async function setup(
  guard: AuthGuardFn,
  options: { client?: AuthClient; kind?: 'canMatch' | 'canActivate' } = {}
) {
  const { client, kind = 'canMatch' } = options;
  const location = { href: '' };
  const routes: Routes = [
    { path: '', pathMatch: 'full', component: Home },
    { path: 'private', component: Private, [kind]: [guard] },
    { path: '**', component: NotFound },
  ];

  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter(routes),
      createAuth(client && { client: () => client }).provideAuth(),
      { provide: APP_BASE_HREF, useValue: '/app/' },
      { provide: DOCUMENT, useFactory: () => documentAt(location) },
    ],
  });

  const harness = await RouterTestingHarness.create();

  return {
    location,
    harness,
    http: TestBed.inject(HttpTestingController),
    text: () => harness.routeNativeElement?.textContent,
  };
}

const unauthorized = { status: 401, statusText: 'Unauthorized' };
const nextTask = () => new Promise((resolve) => setTimeout(resolve));

describe('authenticatedGuard', () => {
  it('waits for the user, then lets them in', async () => {
    const { harness, http, text } = await setup(authenticatedGuard);

    const navigation = harness.navigateByUrl('/private');
    await nextTask();
    expect(text()).toBeUndefined();
    http.expectOne('/bff/user').flush(jane);
    await navigation;

    expect(text()).toBe('private');
  });

  it.each(['canMatch', 'canActivate'] as const)(
    'sends an anonymous user to the login with the requested url, and shows no other page (%s)',
    async (kind) => {
      const { harness, http, location, text } = await setup(authenticatedGuard, { kind });
      http.expectOne('/bff/user').flush(null, unauthorized);
      await harness.navigateByUrl('/');

      void harness.navigateByUrl('/private?page=2&sort=name#top');
      await nextTask();

      expect(location.href).toBe(
        `/bff/login?returnUrl=${encodeURIComponent('/app/private?page=2&sort=name#top')}`
      );
      // Neither the private page nor the `**` route
      expect(text()).toBe('home');
      expect(TestBed.inject(Router).currentNavigation()).not.toBeNull();
      expect(TestBed.inject(Location).path()).toBe('');
    }
  );

  it('lets the user in after a login that stays on the page', async () => {
    let session: object | undefined;
    const login = vi.fn(() => void (session = jane));
    const client = { loadUser: () => session, login, logout: () => undefined };
    const { harness, text } = await setup(authenticatedGuard, { client });

    await harness.navigateByUrl('/private?page=2');

    expect(login).toHaveBeenCalledExactlyOnceWith('/app/private?page=2');
    expect(text()).toBe('private');
  });

  it('does not match when that login is abandoned', async () => {
    const client = {
      loadUser: () => undefined,
      login: () => undefined,
      logout: () => undefined,
    };
    const { harness, text } = await setup(authenticatedGuard, { client });

    await harness.navigateByUrl('/private');

    expect(text()).toBe('not found');
  });
});

describe('anonymousGuard', () => {
  it('lets an anonymous user in', async () => {
    const { harness, http, text } = await setup(anonymousGuard());
    http.expectOne('/bff/user').flush(null, unauthorized);

    await harness.navigateByUrl('/private');

    expect(text()).toBe('private');
  });

  it.each([
    { options: undefined, url: '/', page: 'home' },
    { options: { redirectTo: '/other?from=guard' }, url: '/other?from=guard', page: 'not found' },
    { options: { redirectTo: ['/', 'other'] }, url: '/other', page: 'not found' },
  ])('redirects a signed-in user to $url', async ({ options, url, page }) => {
    const { harness, http, text } = await setup(anonymousGuard(options));
    http.expectOne('/bff/user').flush(jane);

    await harness.navigateByUrl('/private');

    expect(TestBed.inject(Router).url).toBe(url);
    expect(text()).toBe(page);
  });
});
