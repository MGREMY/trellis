import { AuthGuardFn } from '../authentication/auth-guards';
import { Auth } from '../authentication/create-auth';
import {
  AUTHORIZATION_SERVICE,
  AuthorizationService,
  IAuthorizationService,
} from './authorization-service';
import { authorizedGuard, AuthorizedGuardOptions } from './authorized-guard';
import { defaultHandlers } from './handlers';
import { AuthorizationHandlers, Requirement } from './requirement';

import { MaybeAsync } from '@mgremy/core/utils';

import {
  EnvironmentProviders,
  inject,
  makeEnvironmentProviders,
  provideAppInitializer,
} from '@angular/core';

/** Options of `createAuthorization`. */
export interface CreateAuthorizationOptions<TUser, TValues> {
  /** Loads the permissions of the signed-in user, in an injection context. Never called for an anonymous user */
  permissions?: () => MaybeAsync<readonly string[]>;
  /** Handlers by key of the requirements. They replace `defaultHandlers`: spread it to keep them */
  handlers?: AuthorizationHandlers<TUser, TValues>;
  /** Page shown to a signed-in user who lacks a right, `/forbidden` by default */
  forbiddenUrl?: string;
}

/** The authorization of an application, typed by its user and its handlers. Created by `createAuthorization`. */
export interface Authorization<TRequirement> {
  /** Provides the authorization and loads the permissions before the application starts. Requires `provideAuth()` */
  provideAuthorization: () => EnvironmentProviders;
  /** Injects the authorization service */
  injectAuthorization: () => IAuthorizationService<TRequirement>;
  /** Creates a guard letting in the users who meet a requirement */
  authorizedGuard: (requirement: TRequirement, options?: AuthorizedGuardOptions) => AuthGuardFn;
}

/**
 * Requirement accepted by the authorization of an application.
 *
 * @example
  export type AppRequirement = RequirementOf<typeof authorization>;
 */
export type RequirementOf<TAuthorization> =
  TAuthorization extends Authorization<infer TRequirement> ? TRequirement : never;

/**
 * Creates the authorization of an application. Its requirements only accept the keys of the handlers, with the values
 * they expect. The application does not start when the permissions cannot be loaded.
 *
 * @param auth - The authentication of the application, created by `createAuth`
 * @param options - Permissions, handlers and forbidden page
 * @returns The provider, the inject function and the guard
 *
 * @example
  export const authorization = createAuthorization(auth, {
    permissions: () => inject(HttpClient).get<string[]>('/api/roles/me/permissions'),
    handlers: {
      ...defaultHandlers,
      team: (user, team: string) => user.teams.includes(team),
    },
  });
  export const { provideAuthorization, injectAuthorization, authorizedGuard } = authorization;
 */
export function createAuthorization<TUser, TValues = { permissions: string | readonly string[] }>(
  auth: Auth<TUser>,
  options: CreateAuthorizationOptions<NoInfer<TUser>, TValues> = {}
): Authorization<Requirement<TUser, TValues>> {
  const { permissions, handlers = defaultHandlers, forbiddenUrl = '/forbidden' } = options;

  return {
    provideAuthorization: () =>
      makeEnvironmentProviders([
        {
          provide: AUTHORIZATION_SERVICE,
          useFactory: () =>
            new AuthorizationService(auth.injectAuth(), handlers, permissions, forbiddenUrl),
        },
        provideAppInitializer(() => inject(AUTHORIZATION_SERVICE).whenReady()),
      ]),
    injectAuthorization: () => inject(AUTHORIZATION_SERVICE),
    authorizedGuard,
  };
}
