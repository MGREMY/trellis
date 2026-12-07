import { provideAuth, provideAuthorization } from './auth';
import { provideErrorHandling } from './errors/error-handling';
import { provideAppTranslation } from './translation';

import {
  bffInterceptor,
  errorInterceptor,
  provideStorageConfig,
  provideThemeConfig,
} from '@mgremy/core';

import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { EnvironmentProviders, makeEnvironmentProviders } from '@angular/core';

/**
 * Connects the application to its backend: HTTP, session, permissions, errors and translations. Requires
 * `provideConfig()`, given by `main.ts` once the configuration is loaded, and `provideShell()`.
 */
export function providePlatform(): EnvironmentProviders {
  return makeEnvironmentProviders([
    provideHttpClient(withInterceptors([errorInterceptor, bffInterceptor])),
    provideStorageConfig(),
    provideThemeConfig(),
    provideAuth(),
    provideAuthorization(),
    provideErrorHandling(),
    provideAppTranslation(),
  ]);
}
