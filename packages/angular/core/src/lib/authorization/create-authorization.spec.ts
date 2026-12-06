import { AuthClient } from '../auth/auth-service';
import { createAuth } from '../auth/create-auth';
import { AUTHORIZATION_SERVICE } from './authorization-service';
import { createAuthorization, RequirementOf } from './create-authorization';
import { defaultHandlers, permissionHandler } from './handlers';
import { Requirement } from './requirement';

import { HttpClient, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationInitStatus, computed, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';

interface User {
  name: string;
  roles?: string[] | null;
  claims: Record<string, string[]>;
}

const jane: User = { name: 'Jane', roles: ['admin', 'editor'], claims: { team: ['ops'] } };
const joe: User = { name: 'Joe', claims: {} };

const session = { user: undefined as User | undefined };
const client: AuthClient = {
  loadUser: () => Promise.resolve(session.user),
  login: () => undefined,
  logout: () => undefined,
};

const auth = createAuth<User>({ client: () => client });
const authorization = createAuthorization(auth, {
  permissions: () => inject(HttpClient).get<string[]>('/api/permissions'),
  handlers: {
    ...defaultHandlers,
    roles: permissionHandler((user) => user.roles),
    claim: (user, claim: { type: string; value: string }) =>
      user.claims[claim.type]?.includes(claim.value) ?? false,
    broken: (): boolean => {
      throw new Error('broken handler');
    },
  },
});

type AppRequirement = RequirementOf<typeof authorization>;

const nextTask = () => new Promise((resolve) => setTimeout(resolve));

function setup(user: User | undefined) {
  session.user = user;

  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      auth.provideAuth(),
      authorization.provideAuthorization(),
    ],
  });

  return {
    started: TestBed.inject(ApplicationInitStatus).donePromise,
    http: TestBed.inject(HttpTestingController),
    authService: TestBed.runInInjectionContext(auth.injectAuth),
    service: TestBed.runInInjectionContext(authorization.injectAuthorization),
  };
}

async function setupJane(permissions = ['users:read', 'users:write']) {
  const test = setup(jane);
  await nextTask();
  test.http.expectOne('/api/permissions').flush(permissions);
  await test.started;
  return test;
}

describe('createAuthorization', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  describe('permissions', () => {
    it('are loaded after the user, before the application starts', async () => {
      const { authService, http, service, started } = setup(jane);
      http.expectNone('/api/permissions');
      expect(authService.isAuthenticated()).toBe(false);

      await nextTask();
      expect(authService.isAuthenticated()).toBe(true);
      http.expectOne('/api/permissions').flush(['users:read']);
      await started;

      expect(service.permissions()).toEqual(['users:read']);
    });

    it('are not loaded for an anonymous user', async () => {
      const { http, service, started } = setup(undefined);
      await started;

      http.expectNone('/api/permissions');
      expect(service.permissions()).toEqual([]);
    });

    it('stop the start of the application when they cannot be loaded', async () => {
      const { http, started } = setup(jane);
      await nextTask();

      http.expectOne('/api/permissions').flush(null, { status: 500, statusText: 'Server error' });

      await expect(started).rejects.toMatchObject({ status: 500 });
    });

    it('are loaded once per session', async () => {
      const { http, authService, service } = await setupJane();
      await service.whenReady();
      http.expectNone('/api/permissions');

      await authService.logout();
      expect(service.permissions()).toEqual([]);

      session.user = joe;
      await authService.login();
      expect(service.isAuthorized({ permissions: 'users:read' })).toBe(false);

      const ready = service.whenReady();
      await nextTask();
      http.expectOne('/api/permissions').flush(['blogs:read']);
      await ready;
      expect(service.permissions()).toEqual(['blogs:read']);
    });

    it('do not survive a logout nobody was watching', async () => {
      const { http, authService, service } = await setupJane();

      await authService.logout();
      TestBed.tick();
      session.user = joe;
      await authService.login();

      expect(service.permissions()).toEqual([]);
      http.expectNone('/api/permissions');
    });
  });

  describe('isAuthorized', () => {
    it.each<{ requirement: AppRequirement; expected: boolean }>([
      { requirement: { permissions: 'users:read' }, expected: true },
      { requirement: { permissions: 'users:delete' }, expected: false },
      // Lists: all the values, unless `mode` says any
      { requirement: { permissions: ['users:read', 'users:write'] }, expected: true },
      { requirement: { permissions: ['users:read', 'users:delete'] }, expected: false },
      { requirement: { permissions: ['users:read', 'users:delete'], mode: 'any' }, expected: true },
      { requirement: { permissions: ['users:delete'], mode: 'any' }, expected: false },
      { requirement: { roles: ['admin', 'other'], mode: undefined }, expected: false },
      { requirement: { roles: ['admin', 'other'], mode: 'any' }, expected: true },
      // Keys: AND, whatever the mode
      {
        requirement: { permissions: 'users:read', claim: { type: 'team', value: 'ops' } },
        expected: true,
      },
      {
        requirement: { permissions: 'users:read', claim: { type: 'team', value: 'hr' } },
        expected: false,
      },
      {
        requirement: { permissions: 'users:read', roles: 'other', mode: 'any' },
        expected: false,
      },
      // Array: OR
      { requirement: [{ permissions: 'users:delete' }, { roles: 'admin' }], expected: true },
      { requirement: [{ permissions: 'users:delete' }, { roles: 'other' }], expected: false },
      // Function
      { requirement: (user) => user.name === 'Jane', expected: true },
      { requirement: (user) => user.name === 'Joe', expected: false },
    ])('$requirement: $expected', async ({ requirement, expected }) => {
      const { service } = await setupJane();

      expect(service.isAuthorized(requirement)).toBe(expected);
    });

    it.each<{ name: string; requirement: Requirement; logged: boolean }>([
      { name: 'a key without handler', requirement: { unknown: 'x' }, logged: true },
      {
        name: 'a key of Object.prototype',
        requirement: { ['toString' as string]: 'x' },
        logged: true,
      },
      {
        name: 'a key without handler next to a met one',
        requirement: { roles: 'admin', unknown: 'x' },
        logged: true,
      },
      { name: 'an undefined value', requirement: { roles: undefined }, logged: true },
      {
        name: 'an undefined value next to a met one',
        requirement: { roles: 'admin', permissions: undefined },
        logged: true,
      },
      { name: 'an empty object', requirement: {}, logged: true },
      { name: 'a mode alone', requirement: { mode: 'any' }, logged: true },
      { name: 'an empty array', requirement: [], logged: true },
      { name: 'an array of empty objects', requirement: [{}], logged: true },
      { name: 'an empty list of values', requirement: { permissions: [] }, logged: false },
      {
        name: 'an empty list of values in any mode',
        requirement: { permissions: [], mode: 'any' },
        logged: false,
      },
      { name: 'a handler that throws', requirement: { broken: true }, logged: true },
      {
        name: 'a function that throws',
        requirement: () => {
          throw new Error('broken function');
        },
        logged: true,
      },
      {
        name: 'a function returning a promise',
        requirement: (() => Promise.resolve(true)) as unknown as () => boolean,
        logged: false,
      },
    ])('denies $name', async ({ requirement, logged }) => {
      await setupJane();
      const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);

      const authorized = TestBed.inject(AUTHORIZATION_SERVICE).isAuthorized(requirement);
      const calls = consoleError.mock.calls.length;
      consoleError.mockRestore();

      expect(authorized).toBe(false);
      expect(calls > 0).toBe(logged);
    });

    it('denies everything to an anonymous user, without running the checks', async () => {
      const { service, started } = setup(undefined);
      await started;
      const check = vi.fn(() => true);

      expect(service.isAuthorized(check)).toBe(false);
      expect(service.isAuthorized({ roles: 'admin' })).toBe(false);
      expect(check).not.toHaveBeenCalled();
    });

    it('denies a user without the list read by the handler', async () => {
      const { http, service, started } = setup(joe);
      await nextTask();
      http.expectOne('/api/permissions').flush([]);
      await started;

      expect(service.isAuthorized({ roles: 'admin' })).toBe(false);
    });

    it('is reactive', async () => {
      const { http, authService, service, started } = setup(jane);
      const canRead = computed(() => service.isAuthorized({ permissions: 'users:read' }));
      expect(canRead()).toBe(false);

      await nextTask();
      http.expectOne('/api/permissions').flush(['users:read']);
      await started;
      expect(canRead()).toBe(true);

      authService.clear();
      expect(canRead()).toBe(false);
    });
  });

  it('checks the permissions, and has none without a loader, by default', async () => {
    session.user = jane;
    const defaults = createAuthorization(auth);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        auth.provideAuth(),
        defaults.provideAuthorization(),
      ],
    });
    await TestBed.inject(ApplicationInitStatus).donePromise;
    const service = TestBed.runInInjectionContext(defaults.injectAuthorization);

    expect(service.forbiddenUrl).toBe('/forbidden');
    expect(service.isAuthorized({ permissions: 'users:read' })).toBe(false);
    expect(service.isAuthorized((user) => user.name === 'Jane')).toBe(true);
    // @ts-expect-error -- only the default handlers are known
    expectTypeOf(service.isAuthorized).toBeCallableWith({ roles: 'admin' });
  });
});

// Checked by the compiler (`typecheck` target): creating a guard runs nothing
describe('types of the requirements', () => {
  const { authorizedGuard } = authorization;

  it('accept the keys and the values of the handlers', () => {
    authorizedGuard({ permissions: 'users:read', roles: ['admin'], mode: 'any' });
    authorizedGuard([{ claim: { type: 'team', value: 'ops' } }, { roles: 'admin' }]);
    authorizedGuard((user) => {
      expectTypeOf(user).toEqualTypeOf<User>();
      return true;
    });

    expectTypeOf<AppRequirement>().not.toBeAny();
    expectTypeOf<AppRequirement>().toExtend<Requirement>();
  });

  it('refuse an unknown key', () => {
    // @ts-expect-error -- no such handler
    authorizedGuard({ permission: 'users:read' });
    // @ts-expect-error -- no such handler, next to a known one
    authorizedGuard({ permissions: 'users:read', team: 'ops' });
    // @ts-expect-error -- no such handler, in a list
    authorizedGuard([{ roles: 'admin' }, { team: 'ops' }]);
  });

  it('refuse a value of the wrong type', () => {
    // @ts-expect-error -- a string or a list of strings
    authorizedGuard({ permissions: 1 });
    // @ts-expect-error -- `value` is missing
    authorizedGuard({ claim: { type: 'team' } });
    // @ts-expect-error -- `all` or `any`
    authorizedGuard({ roles: 'admin', mode: 'some' });
    // @ts-expect-error -- `age` is not on the user
    authorizedGuard((user) => user.age > 18);
  });
});
