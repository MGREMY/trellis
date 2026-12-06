import { InjectionToken, Provider } from '@angular/core';

/** Injection token of the build-time environment values. */
export const ENVIRONMENT_VALUE = new InjectionToken<IEnvironment>('ENVIRONMENT_VALUE');

/** Build-time values; `apiUrl` and `defaultLanguage` can be overridden at runtime (see `loadRuntimeConfig`) */
export interface IEnvironment {
  production: boolean;
  apiUrl: string;
  defaultLanguage: string;
}

/**
 * Provides the build-time environment values.
 *
 * @param options.value - The environment values
 * @returns The providers
 */
export function provideEnvironmentConfig(options: { value: IEnvironment }): Provider[] {
  return [{ provide: ENVIRONMENT_VALUE, useValue: options.value }];
}
