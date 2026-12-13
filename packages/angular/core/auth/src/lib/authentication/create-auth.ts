import { bffClient } from '../bff/bff-client';
import { anonymousGuard, authenticatedGuard } from './auth-guards';
import { AUTH_SERVICE, AuthClient, AuthService, IAuthService } from './auth-service';

import { BffUser } from '@mgremy/core/models';

import {
  EnvironmentProviders,
  inject,
  makeEnvironmentProviders,
  provideAppInitializer,
  Type,
} from '@angular/core';

/** Options of `createAuth`. */
export interface CreateAuthOptions<TUser> {
  /** Creates the client holding the session, in an injection context. `bffClient()` by default */
  client?: () => AuthClient;
  /** Validates or converts the user loaded by the client; an error it throws fails the load */
  parse?: (user: unknown) => TUser;
  /** Replaces the whole service: `client` and `parse` are then not used */
  service?: Type<IAuthService<TUser>>;
}

/** The authentication of an application, typed by its user. Created by `createAuth`. */
export interface Auth<TUser> {
  /** Provides the authentication and loads the user before the application starts */
  provideAuth: () => EnvironmentProviders;
  /** Injects the authentication service */
  injectAuth: () => IAuthService<TUser>;
  /** Lets the signed-in users in, sends the others to the login */
  authenticatedGuard: typeof authenticatedGuard;
  /** Creates a guard letting only the anonymous users in */
  anonymousGuard: typeof anonymousGuard;
}

/**
 * Creates the authentication of an application. Without option, the session is the one of a BFF and the user a
 * `BffUser`. The application does not start when the user cannot be loaded; having no session is not a failure.
 *
 * @param options - Client, validation of the user or custom service
 * @returns The provider, the inject function and the guards
 *
 * @example
  export const auth = createAuth({ parse: MyUserSchema.parse });
  export const { provideAuth, injectAuth, authenticatedGuard, anonymousGuard } = auth;
 */
export function createAuth<TUser = BffUser>(options: CreateAuthOptions<TUser> = {}): Auth<TUser> {
  const { client = bffClient(), parse, service } = options;

  return {
    provideAuth: () =>
      makeEnvironmentProviders([
        service
          ? { provide: AUTH_SERVICE, useClass: service }
          : { provide: AUTH_SERVICE, useFactory: () => new AuthService(client(), parse) },
        provideAppInitializer(() => inject(AUTH_SERVICE).whenReady()),
      ]),
    injectAuth: () => inject(AUTH_SERVICE),
    authenticatedGuard,
    anonymousGuard,
  };
}
