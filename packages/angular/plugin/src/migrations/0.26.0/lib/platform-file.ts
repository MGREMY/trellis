/** What the platform file of the application is made of. */
export interface PlatformOptions {
  /** Module specifier of the environment, relative to the platform file */
  environment: string;
  /** Whether the application had an authentication */
  auth: boolean;
  /** Endpoints of the BFF the application set, as written in its source: `bffClient()` knows the default ones */
  endpoints: { userUrl?: string; loginUrl?: string };
}

/**
 * Writes the `platform.ts` of an application migrated to 0.26.
 *
 * @param options - What the application had
 * @returns The content of the file
 */
export function platformFile(options: PlatformOptions): string {
  const { environment, auth, endpoints } = options;
  const urls = Object.entries(endpoints).map(([key, value]) => `${key}: ${value}`);
  const client = urls.length > 0 ? `client: bffClient({ ${urls.join(', ')} }), ` : '';

  const core = [
    ...(urls.length > 0 ? ['bffClient'] : []),
    ...(auth ? ['createAuth', 'createAuthorization'] : []),
    'createConfig',
    ...(auth ? ['defaultHandlers', 'permissionHandler'] : []),
  ].sort();

  return `import { environment } from '${environment}';

import { ${core.join(', ')} } from '@mgremy/core';
${auth ? "import { BffUserSchema } from '@mgremy/core/models';\n" : ''}
import * as z from 'zod';

/** Configuration of the application: the build-time environment, overridden by assets/config.json */
export const { loadConfig, provideConfig, injectConfig } = createConfig({
  schema: z.object({ apiUrl: z.string(), defaultLanguage: z.string() }),
  environment,
});
${
  auth
    ? `
/** The user of the BFF session, with its roles */
export const AppUserSchema = BffUserSchema.extend({ roles: z.array(z.string()).nullish() });

/** Authentication through the BFF session */
export const auth = createAuth({ ${client}parse: AppUserSchema.parse });
export const { provideAuth, injectAuth } = auth;

/** Authorization by the roles of the user */
export const authorization = createAuthorization(auth, {
  handlers: { ...defaultHandlers, roles: permissionHandler((user) => user.roles) },
});
export const { provideAuthorization, injectAuthorization } = authorization;
`
    : ''
}`;
}
