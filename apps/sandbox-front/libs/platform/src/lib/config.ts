import { environment } from '../environments/environment';

import { createConfig } from '@mgremy/core';

import * as z from 'zod';

/** Configuration of the application: the build-time environment, overridden by `assets/config.json` */
export const { loadConfig, provideConfig, injectConfig } = createConfig({
  schema: z.object({
    /** Base URL of the API, behind the same origin as the application */
    apiUrl: z.string(),
    /** Language of a user who has not chosen one */
    defaultLanguage: z.string(),
    /** Answers the API and the BFF in the browser; ignored by a production build, which has no simulated backend */
    fakeBack: z.boolean(),
  }),
  environment,
});
