import { bffClient } from '../bff/bff-client';
import { AUTH_SERVICE, AuthClient, IAuthService } from './auth-service';
import { Auth, createAuth } from './create-auth';

import { BffUser, BffUserSchema } from '@mgremy/core/models';

import { APP_BASE_HREF, Location } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationInitStatus, computed, DOCUMENT, Injectable, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import * as z from 'zod';

const jane = { sub: '1', name: 'Jane', email: null, logoutUrl: '/bff/logout?sid=1' };

const unauthorized = { status: 401, statusText: 'Unauthorized' };
const serverError = { status: 500, statusText: 'Server error' };

/** Login and logout redirect the browser: `location` records the target instead */
function setup<TUser>(auth: Auth<TUser>) {
  const location = { href: '' };

  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      auth.provideAuth(),
      { provide: APP_BASE_HREF, useValue: '/app/' },
      { provide: DOCUMENT, useValue: { location } },
    ],
  });

  return {
    location,
    service: TestBed.runInInjectionContext(() => auth.injectAuth()),
    http: TestBed.inject(HttpTestingController),
    started: TestBed.inject(ApplicationInitStatus).donePromise,
  };
}

async function isSettled(promise: Promise<unknown>): Promise<boolean> {
  let settled = false;
  const settle = () => (settled = true);
  promise.then(settle, settle);
  await new Promise((resolve) => setTimeout(resolve));
  return settled;
}

describe('createAuth', () => {
  describe('with the BFF client', () => {
    it('loads the user before the application starts', async () => {
      const { service, http, started } = setup(createAuth());

      expect(await isSettled(started)).toBe(false);
      http.expectOne('/bff/user').flush(jane);
      await started;

      expect(service.user()).toEqual(jane);
      expect(service.isAuthenticated()).toBe(true);
      expectTypeOf(service).toEqualTypeOf<IAuthService<BffUser>>();
    });

    it('starts anonymous on a 401', async () => {
      const { service, http, started } = setup(createAuth());

      http.expectOne('/bff/user').flush(null, unauthorized);
      await started;

      expect(service.user()).toBeUndefined();
      expect(service.isAuthenticated()).toBe(false);
    });

    it('does not start on any other failure', async () => {
      const { http, started } = setup(createAuth());

      http.expectOne('/bff/user').flush(null, serverError);

      await expect(started).rejects.toMatchObject({ status: 500 });
    });

    it('does not start when the BFF answers something else than a user', async () => {
      const { http, started } = setup(createAuth());

      http.expectOne('/bff/user').flush({ name: 'Jane' });

      await expect(started).rejects.toBeInstanceOf(z.ZodError);
    });

    it('gives the extra fields of the BFF to parse, which types the user', async () => {
      const schema = BffUserSchema.extend({ team: z.string().toUpperCase() });
      const { service, http, started } = setup(createAuth({ parse: schema.parse }));

      http.expectOne('/bff/user').flush({ ...jane, team: 'ops' });
      await started;

      expect(service.user()?.team).toBe('OPS');
      expectTypeOf(service.user()).toEqualTypeOf<z.output<typeof schema> | undefined>();
    });

    it('loads the user once for whenReady(), and each time for init()', async () => {
      const { service, http, started } = setup(createAuth());
      const ready = Promise.all([service.whenReady(), service.whenReady()]);
      http.expectOne('/bff/user').flush(jane);
      await Promise.all([started, ready]);

      await service.whenReady();
      http.expectNone('/bff/user');

      const reloaded = service.init();
      http.expectOne('/bff/user').flush({ ...jane, name: 'Jane Doe' });
      await reloaded;

      expect(service.user()?.name).toBe('Jane Doe');
    });

    it('keeps the user when a reload fails', async () => {
      const { service, http, started } = setup(createAuth());
      http.expectOne('/bff/user').flush(jane);
      await started;

      const reloaded = service.init();
      http.expectOne('/bff/user').flush(null, serverError);

      await expect(reloaded).rejects.toMatchObject({ status: 500 });
      expect(service.user()).toEqual(jane);
    });

    it('leaves to the login with the external url of the route, without settling', async () => {
      const { service, http, location, started } = setup(
        createAuth({ client: bffClient({ userUrl: '/auth/me', loginUrl: '/auth/login' }) })
      );
      http.expectOne('/auth/me').flush(null, unauthorized);
      await started;

      const login = service.login('/users?page=2&sort=name');

      expect(location.href).toBe(
        `/auth/login?returnUrl=${encodeURIComponent('/app/users?page=2&sort=name')}`
      );
      expect(await isSettled(login)).toBe(false);
    });

    it('comes back to the current page by default', async () => {
      const { service, http, location, started } = setup(createAuth());
      http.expectOne('/bff/user').flush(null, unauthorized);
      await started;
      TestBed.inject(Location).go('/users', 'page=2');

      void service.login();

      expect(location.href).toBe(`/bff/login?returnUrl=${encodeURIComponent('/app/users?page=2')}`);
    });

    it('leaves to the logout url of the session, without settling', async () => {
      const { service, http, location, started } = setup(createAuth());
      http.expectOne('/bff/user').flush(jane);
      await started;

      const logout = service.logout();

      expect(location.href).toBe('/bff/logout?sid=1');
      expect(await isSettled(logout)).toBe(false);
    });

    it('does not log an anonymous user out', async () => {
      const { service, http, location, started } = setup(createAuth());
      http.expectOne('/bff/user').flush(jane);
      await started;

      service.clear();
      await service.logout();

      expect(service.isAuthenticated()).toBe(false);
      expect(location.href).toBe('');
    });
  });

  describe('with a custom client', () => {
    it('accepts values and Observables, and follows a login that stays on the page', async () => {
      let session: { id: number } | null = null;
      const client: AuthClient = {
        loadUser: () => of(session),
        login: () => void (session = { id: 7 }),
        logout: () => Promise.resolve(),
      };
      const { service, started } = setup(createAuth<{ id: number }>({ client: () => client }));
      await started;
      expect(service.isAuthenticated()).toBe(false);

      await service.login('/');
      expect(service.user()).toEqual({ id: 7 });

      await service.logout();
      expect(service.isAuthenticated()).toBe(false);
    });
  });

  it('uses a custom service, also for the generic code', async () => {
    const { service, started } = setup(createAuth<string>({ service: CustomAuth }));
    await started;

    expect(service).toBeInstanceOf(CustomAuth);
    expect(TestBed.inject(AUTH_SERVICE)).toBe(service);
    expect(service.user()).toBe('jane');
  });
});

@Injectable()
class CustomAuth implements IAuthService<string> {
  readonly user = signal<string | undefined>(undefined);
  readonly isAuthenticated = computed(() => this.user() !== undefined);

  async whenReady() {
    await this.init();
  }

  async init() {
    this.user.set('jane');
  }

  async login() {
    await this.init();
  }

  async logout() {
    this.clear();
  }

  clear() {
    this.user.set(undefined);
  }
}
