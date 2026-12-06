import { MaybeAsync } from '@mgremy/core/utils';

import { inject, InjectionToken, LOCALE_ID, Signal, signal } from '@angular/core';

/** Injection token of the translation service, provided by `provideTranslation` (`@mgremy/core/translation`). */
export const TRANSLATION_SERVICE = new InjectionToken<ITranslationService>('TRANSLATION_SERVICE');

/**
 * Injection token of the locale used to format dates and numbers: the current language when translations are
 * provided, `LOCALE_ID` otherwise.
 */
export const CURRENT_LOCALE = new InjectionToken<Signal<string>>('CURRENT_LOCALE', {
  providedIn: 'root',
  factory: () => signal(inject(LOCALE_ID)).asReadonly(),
});

/**
 * Provides the translations of a language, as a (nested) object of keys. Runs in an injection context.
 * The results of all the sources are deep-merged, in order: the last one wins.
 */
export type TranslationSource = (lang: string) => MaybeAsync<object>;

/** Translations and current language of the application. */
export interface ITranslationService {
  /** Code of the current language */
  readonly currentLanguage: Signal<string>;
  /** Codes of the available languages */
  readonly languages: readonly string[];

  /** Loads the current language; run before the first render so that it is translated */
  init(): Promise<void>;
  /**
   * Switches to the language `code`, once its translations are loaded. An unavailable code is ignored with a
   * warning, a loading failure is logged and keeps the current language. When called several times, the last
   * selection wins.
   */
  setLanguage(code: string): Promise<void>;

  /**
   * Returns the translation of `key` in the current language.
   *
   * @param key - A translation key, or several
   * @param params - Values interpolated into the translation
   * @returns The translation, or one per key when `key` is an array
   */
  instant(key: string, params?: Record<string, string>): string;
  /** @inheritdoc */
  instant(key: string[], params?: Record<string, string>): string[];
  /** @inheritdoc */
  instant(key: string | string[], params?: Record<string, string>): string | string[];
}
