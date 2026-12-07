import { App } from './app';
import { appConfig } from './app.config';

import { ApplicationRef, mergeApplicationConfig } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { loadConfig, provideConfig } from '@sandbox/platform';

/** Starts the application, or tells the user that it cannot start: no configuration, or a failed startup request */
export async function bootstrap(): Promise<ApplicationRef | undefined> {
  try {
    const config = await loadConfig();
    // `ngDevMode` is the constant `false` in a production build, which drops the import with its chunk
    const fakeBack =
      ngDevMode && config.fakeBack
        ? (await import('../fake-back/provide-fake-back')).provideFakeBack()
        : [];

    return await bootstrapApplication(
      App,
      mergeApplicationConfig(appConfig, { providers: [provideConfig(config), fakeBack] })
    );
  } catch (error) {
    console.error(error);
    showStartupError();
    return undefined;
  }
}

/** Nothing of the application can be used here, not even the translations */
function showStartupError(): void {
  const message = document.createElement('p');
  message.setAttribute('role', 'alert');
  message.className = 'p-4';
  message.textContent = 'The application could not be started. Please try again later.';
  document.body.replaceChildren(message);
}
