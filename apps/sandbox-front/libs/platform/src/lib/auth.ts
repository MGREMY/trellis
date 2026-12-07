import { injectConfig } from './config';

import { createAuth, createAuthorization, RequirementOf } from '@mgremy/core';
import { PermissionsSchema } from '@mgremy/core/models';
import { zParse } from '@mgremy/core/utils';

import { HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';

/** Authentication: the session of the BFF */
export const auth = createAuth();
export const { provideAuth, injectAuth, authenticatedGuard, anonymousGuard } = auth;

/** Authorization: the permissions given by the roles of the user */
export const authorization = createAuthorization(auth, {
  permissions: () =>
    inject(HttpClient)
      .get(`${injectConfig().apiUrl}/roles/me/permissions`)
      .pipe(zParse(PermissionsSchema)),
});
export const { provideAuthorization, injectAuthorization, authorizedGuard } = authorization;

/** What a route, a navigation entry, a slot contribution... can require from the user */
export type AppRequirement = RequirementOf<typeof authorization>;
