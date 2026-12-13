import { APP_MODULES, AppModule } from './app-module';
import { ModuleRegistry } from './module-registry';

import { TranslationSource } from '@mgremy/core';

import { inject, isDevMode } from '@angular/core';

/**
 * Creates the translation sources of the modules, for `provideTranslation`. The translations of each active module are
 * placed under its id. A language that a module does not have falls back on the first one it declares.
 *
 * @returns The sources, one per module having translations. Must be called in an injection context
 *
 * @example
  provideTranslation(() => ({ languages, sources: [httpSource(), ...moduleSources()] }))
 */
export function moduleSources(): TranslationSource[] {
  // The registry is only injected by the sources: the translation service is still being created here
  return (inject(APP_MODULES, { optional: true }) ?? []).flatMap(({ id, translations }) =>
    translations ? [(lang) => load(id, translations, lang, inject(ModuleRegistry))] : []
  );
}

async function load(
  id: string,
  translations: NonNullable<AppModule['translations']>,
  lang: string,
  registry: ModuleRegistry
): Promise<object> {
  await registry.whenReady();

  if (!registry.isActive(id)) return {};

  let loader = Object.hasOwn(translations, lang) ? translations[lang] : undefined;

  if (!loader) {
    const [fallback] = Object.keys(translations);

    if (isDevMode()) {
      console.warn(
        `Modules: "${id}" has no "${lang}" translations, ${fallback ? `"${fallback}" is used` : 'nor any other'}`
      );
    }
    if (!fallback) return {};

    loader = translations[fallback];
  }

  return { [id]: unwrapDefault(await loader()) };
}

/** An `import()` of a JSON file gives its content as the default export. */
function unwrapDefault(content: object): object {
  return 'default' in content && typeof content.default === 'object' && content.default !== null
    ? content.default
    : content;
}
