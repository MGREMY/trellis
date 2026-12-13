import {
  CURRENT_LOCALE,
  ITranslationService,
  STORAGE_SERVICE,
  TRANSLATION_SERVICE,
  TranslationSource,
} from '@mgremy/core';
import { toPromise } from '@mgremy/core/utils';

import {
  provideTranslateService,
  TranslateLoader,
  TranslateService,
  TranslationObject,
} from '@ngx-translate/core';

import { DOCUMENT, registerLocaleData } from '@angular/common';
import {
  EnvironmentInjector,
  EnvironmentProviders,
  inject,
  Injectable,
  InjectionToken,
  makeEnvironmentProviders,
  provideAppInitializer,
  runInInjectionContext,
  signal,
  Type,
} from '@angular/core';
import { from, Observable } from 'rxjs';

/** A language available in the application. */
export interface TranslationLanguage {
  /** BCP 47 code, such as `fr-FR` */
  code: string;
  /** Angular locale data (`@angular/common/locales/*`), registered for the pipes (date, number...) */
  locale?: unknown;
}

/** Options of `provideTranslation`. */
export interface ProvideTranslationOptions {
  /** Available languages, at least one */
  languages: TranslationLanguage[];
  /** Language used when the user has not chosen one, the first language by default */
  defaultLanguage?: string;
  /** Where the translations come from, see `TranslationSource` */
  sources?: TranslationSource[];
  /** Custom implementation, `TranslationService` by default */
  service?: Type<ITranslationService>;
}

/** Key of the current language in the storage service. */
const LANGUAGE_STORAGE_KEY = 'translation.lang';

const TRANSLATION_OPTIONS = new InjectionToken<ProvideTranslationOptions>('TRANSLATION_OPTIONS');

function isPlainObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function deepMerge(
  target: Record<string, unknown>,
  source: Record<string, unknown>
): Record<string, unknown> {
  const result = { ...target };
  for (const [key, value] of Object.entries(source)) {
    const existing = result[key];
    result[key] =
      isPlainObject(existing) && isPlainObject(value) ? deepMerge(existing, value) : value;
  }
  return result;
}

/** Runs the sources in an injection context, in parallel, and merges their result in order. */
@Injectable()
class SourcesLoader extends TranslateLoader {
  private readonly _injector = inject(EnvironmentInjector);
  private readonly _options = inject(TRANSLATION_OPTIONS);

  getTranslation(lang: string): Observable<TranslationObject> {
    return from(
      Promise.all(
        (this._options.sources ?? []).map(async (source) =>
          toPromise(runInInjectionContext(this._injector, () => source(lang)))
        )
      ).then(
        (results) =>
          results.reduce<Record<string, unknown>>(
            (merged, result) => deepMerge(merged, result as Record<string, unknown>),
            {}
          ) as TranslationObject
      )
    );
  }
}

/** Default `ITranslationService`, based on ngx-translate. */
@Injectable()
export class TranslationService implements ITranslationService {
  private readonly _storageService = inject(STORAGE_SERVICE);
  private readonly _translateService = inject(TranslateService);
  private readonly _document = inject(DOCUMENT);
  private readonly _options = inject(TRANSLATION_OPTIONS);

  readonly languages = this._options.languages.map((language) => language.code);

  private readonly _currentLanguage = signal(this._resolveInitialLanguage());
  readonly currentLanguage = this._currentLanguage.asReadonly();

  /** Last language asked for: a request completing after a newer selection must not overwrite it */
  private _requestedLanguage?: string;

  /** @inheritdoc */
  init(): Promise<void> {
    return this._use(this._currentLanguage());
  }

  /** @inheritdoc */
  async setLanguage(code: string): Promise<void> {
    if (!this.languages.includes(code)) {
      console.warn(`Unknown language "${code}"`);
      return;
    }

    try {
      await this._use(code);
    } catch (error) {
      console.error(`Could not load the "${code}" translations`, error);
    }
  }

  /** @inheritdoc */
  instant(key: string, params?: Record<string, string>): string;
  /** @inheritdoc */
  instant(key: string[], params?: Record<string, string>): string[];
  /** @inheritdoc */
  instant(key: string | string[], params?: Record<string, string>): string | string[] {
    return this._translateService.instant(key, params);
  }

  /** The language is only committed (signal, storage, `<html lang>`) once its translations are loaded */
  private async _use(code: string): Promise<void> {
    this._requestedLanguage = code;

    await toPromise(this._translateService.use(code));

    if (this._requestedLanguage !== code) return;

    this._currentLanguage.set(code);
    this._storageService.setItem(LANGUAGE_STORAGE_KEY, code);
    this._document.documentElement.lang = code;
  }

  /** Stored language, then the default one, then the first available language */
  private _resolveInitialLanguage(): string {
    const stored = this._storageService.getItem(LANGUAGE_STORAGE_KEY);
    if (stored !== undefined && this.languages.includes(stored)) return stored;

    const configured = this._options.defaultLanguage;
    if (configured !== undefined && this.languages.includes(configured)) return configured;

    // provideTranslation refuses an empty list of languages
    return this.languages[0];
  }
}

/**
 * Provides the translations ([ngx-translate](https://ngx-translate.org)) and loads the current language before the
 * application starts: a source that fails, or an empty list of languages, fails the startup. Requires `provideStorage()` and, for `httpSource`,
 * `provideHttpClient()`.
 *
 * @param options - The options, or a function returning them, run in an injection context (to read the
 *   configuration for instance)
 *
 * @example
  provideTranslation(() => ({
    languages: [{ code: 'en-US', locale: localeEn }, { code: 'fr-FR', locale: localeFr }],
    defaultLanguage: injectConfig().defaultLanguage,
    sources: [httpSource()],
  }));
 */
export function provideTranslation(
  options: ProvideTranslationOptions | (() => ProvideTranslationOptions)
): EnvironmentProviders {
  return makeEnvironmentProviders([
    {
      provide: TRANSLATION_OPTIONS,
      useFactory: () => {
        const resolved = typeof options === 'function' ? options() : options;
        if (resolved.languages.length === 0) {
          throw new Error(
            'Translation: provideTranslation() needs at least one language in `languages`'
          );
        }
        for (const language of resolved.languages) {
          if (language.locale !== undefined) registerLocaleData(language.locale);
        }
        return resolved;
      },
    },
    provideTranslateService({ loader: { provide: TranslateLoader, useClass: SourcesLoader } }),
    {
      provide: TRANSLATION_SERVICE,
      // The factory runs in an injection context, which the service constructor needs
      useFactory: () => new (inject(TRANSLATION_OPTIONS).service ?? TranslationService)(),
    },
    { provide: CURRENT_LOCALE, useFactory: () => inject(TRANSLATION_SERVICE).currentLanguage },
    provideAppInitializer(() => inject(TRANSLATION_SERVICE).init()),
  ]);
}
