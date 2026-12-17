import { inject, InjectionToken, Provider } from '@angular/core';
import * as z from 'zod';

/** A string that still holds a `${NAME}` placeholder: the container did not replace it. */
const PLACEHOLDER = /\$\{[^}]*\}/;

function isPlainObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

/** A runtime value is ignored when it is empty or an unreplaced placeholder (dev server, unset variable). */
function isUsable(value: unknown): boolean {
  return (
    value !== undefined && value !== '' && !(typeof value === 'string' && PLACEHOLDER.test(value))
  );
}

function merge(environment: unknown, runtime: unknown): unknown {
  if (isPlainObject(environment) && isPlainObject(runtime)) {
    const result: Record<string, unknown> = { ...environment };
    for (const [key, value] of Object.entries(runtime)) {
      result[key] = merge(environment[key], value);
    }
    return result;
  }

  return isUsable(runtime) ? runtime : environment;
}

function deepFreeze<T>(value: T): T {
  if (typeof value === 'object' && value !== null && !Object.isFrozen(value)) {
    Object.freeze(value);
    Object.values(value).forEach(deepFreeze);
  }
  return value;
}

/** Options of `createConfig`. */
export interface CreateConfigOptions<TSchema extends z.ZodType> {
  /** Schema of the configuration, shared by the build-time environment and the runtime `config.json` */
  schema: TSchema;
  /** Build-time values */
  environment: z.input<TSchema>;
}

/**
 * Creates the configuration of an application: one schema for the build-time environment and the runtime
 * `config.json`, which share the same keys.
 *
 * The runtime value wins, unless it is empty or a `${...}` placeholder left as is (dev server, unset container
 * variable): the environment value then applies. The merged result is validated once and deep-frozen. The library
 * imposes no key.
 *
 * @param options - Schema and build-time values
 * @returns `loadConfig` to call before bootstrapping, `provideConfig` to provide its result and `injectConfig` to read it
 *
 * @example
  export const { loadConfig, provideConfig, injectConfig } = createConfig({
    schema: z.object({ apiUrl: z.string(), defaultLanguage: z.string() }),
    environment,
  });

  loadConfig().then((config) =>
    bootstrapApplication(App, { providers: [...appConfig.providers, provideConfig(config)] }));
 */
export function createConfig<TSchema extends z.ZodType>(
  options: CreateConfigOptions<TSchema>
): {
  /**
   * Loads the runtime configuration, merges it over the environment and validates the result.
   *
   * @param url - Location of the runtime file, `assets/config.json` by default
   * @returns The validated, frozen configuration
   * @throws When the file cannot be loaded (non-2xx response) or the merged result does not match the schema
   */
  loadConfig: (url?: string) => Promise<Readonly<z.output<TSchema>>>;
  /** Provides the configuration returned by `loadConfig`. */
  provideConfig: (config: Readonly<z.output<TSchema>>) => Provider;
  /** Returns the configuration. Must run in an injection context. */
  injectConfig: () => Readonly<z.output<TSchema>>;
} {
  type Config = Readonly<z.output<TSchema>>;
  const token = new InjectionToken<Config>('CONFIG');

  return {
    loadConfig: async (url = 'assets/config.json') => {
      const response = await fetch(url, { cache: 'no-cache' });

      if (!response.ok) {
        throw new Error(`Unable to load ${url} (HTTP ${response.status})`);
      }

      const merged = merge(options.environment, await response.json());
      return deepFreeze(options.schema.parse(merged)) as Config;
    },
    provideConfig: (config) => ({ provide: token, useValue: config }),
    injectConfig: () => inject(token),
  };
}
