import { appRoutes } from './app.routes';

import { provideAppModules } from '@mgremy/core/modules';

import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { withBlogsModule } from '@sandbox/blogs/feature';
import { providePlatform } from '@sandbox/platform';
import { withPostsModule } from '@sandbox/posts/feature';
import { provideShell } from '@sandbox/shell';

/** Composition root: one line per module */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(appRoutes, withComponentInputBinding()),
    providePlatform(),
    provideShell(),
    provideAppModules(withBlogsModule(), withPostsModule()),
  ],
};
