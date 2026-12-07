import { AppToast } from '../toast/app-toast';
import { ApiError, ZApiProblem } from './api-problem';
import { toMessage } from './to-message';

import { createErrorHandling } from '@mgremy/core';

import { inject } from '@angular/core';

/** Last step of the errors: a toast, when the module has not handled them. Never changes page */
export const { provideErrorHandling } = createErrorHandling<ApiError | undefined>({
  parse: (response) =>
    response.status === 0 ? { kind: 'offline' } : ZApiProblem.safeParse(response.error).data,
  notify: (error, response) => {
    // bffInterceptor goes to the login
    if (response.status === 401) return;

    inject(AppToast).error(toMessage(error, response.status));
  },
});
