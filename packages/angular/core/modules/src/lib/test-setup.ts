// Shared by the specs, never exported
import { AppModule } from './app-module';
import { provideAppModules } from './provide-app-modules';

import { AuthClient, createAuth, createAuthorization } from '@mgremy/core';

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import {
  ApplicationInitStatus,
  EnvironmentProviders,
  Provider,
  signal,
  WritableSignal,
} from '@angular/core';
import { TestBed } from '@angular/core/testing';

/** Options of `setupModules`. */
export interface ModulesSetup {
  modules: AppModule[];
  /** Ids returned by the back, all the modules by default */
  enabled?: string[];
  /** Permissions of the user, anonymous when `null` */
  permissions?: string[] | null;
  /** Without it, neither the authentication nor the authorization is provided */
  withAuth?: boolean;
  providers?: (Provider | EnvironmentProviders)[];
}

/** Builds a module with only what a test needs. */
export function testModule(id: string, module: Partial<AppModule> = {}): AppModule {
  return { id, routes: () => Promise.resolve([]), ...module };
}

/** Waits for the promises and the timers that are already due. */
export const nextTask = () => new Promise<void>((resolve) => setTimeout(resolve));

/** A promise settled by the test. */
export function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((res, rej) => ((resolve = res), (reject = rej)));

  return { promise, resolve, reject };
}

/** Provides the modules with the authentication and the authorization of the library, on a fake session. */
export function setupModules({
  modules,
  enabled = modules.map(({ id }) => id),
  permissions = [],
  withAuth = true,
  providers = [],
}: ModulesSetup) {
  const session: WritableSignal<string[] | null> = signal(permissions);
  const client: AuthClient = {
    loadUser: () => Promise.resolve(session() && { name: 'Jane' }),
    login: () => session.update((current) => current ?? []),
    logout: () => session.set(null),
  };
  const auth = createAuth({ client: () => client });
  const authorization = createAuthorization(auth, { permissions: () => session() ?? [] });

  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      withAuth ? [auth.provideAuth(), authorization.provideAuthorization()] : [],
      provideAppModules(...modules.map((module) => ({ module }))),
      providers,
    ],
  });

  const started = TestBed.inject(ApplicationInitStatus).donePromise;
  const http = TestBed.inject(HttpTestingController);

  return {
    session,
    started,
    http,
    /** Answers the request of the active modules */
    answer: async (ids = enabled) => {
      await nextTask();
      http.expectOne('/api/modules').flush(ids);
      await nextTask();
    },
  };
}

/** `setupModules`, once the application has started. */
export async function startModules(options: ModulesSetup) {
  const setup = setupModules(options);

  if (options.permissions !== null) await setup.answer();
  await setup.started;

  return setup;
}
