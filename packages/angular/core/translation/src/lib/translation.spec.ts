import { httpSource } from './http-source';
import { provideTranslation, ProvideTranslationOptions } from './translation';

import {
  CURRENT_LOCALE,
  ITranslationService,
  STORAGE_SERVICE,
  TRANSLATION_SERVICE,
} from '@mgremy/core';

import { DOCUMENT } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeFr from '@angular/common/locales/fr';
import { ApplicationInitStatus, inject, InjectionToken, LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';

const MARKER = new InjectionToken<string>('MARKER', {
  providedIn: 'root',
  factory: () => 'marker',
});

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((res, rej) => ((resolve = res), (reject = rej)));
  return { promise, resolve, reject };
}

function setup(
  options: Partial<ProvideTranslationOptions> | (() => ProvideTranslationOptions) = {},
  stored?: string
) {
  const storage = new Map<string, string>(stored ? [['translation.lang', stored]] : []);
  const storageService = {
    getItem: (key: string) => storage.get(key),
    setItem: vi.fn((key: string, value: string) => storage.set(key, value)),
  };
  const resolved =
    typeof options === 'function'
      ? options
      : {
          languages: [{ code: 'fr-FR' }, { code: 'en-US' }],
          defaultLanguage: 'fr-FR',
          sources: [(lang: string) => ({ hello: `hello ${lang}` })],
          ...options,
        };

  TestBed.configureTestingModule({
    providers: [
      { provide: STORAGE_SERVICE, useValue: storageService },
      provideTranslation(resolved),
    ],
  });

  const ready = TestBed.inject(ApplicationInitStatus).donePromise;
  const service = TestBed.inject(TRANSLATION_SERVICE) as ITranslationService;

  return { service, ready, storage, document: TestBed.inject(DOCUMENT) };
}

describe('provideTranslation', () => {
  beforeEach(() => {
    vi.spyOn(console, 'warn').mockImplementation(() => undefined);
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
  });

  it('loads the current language before the application starts', async () => {
    const { service, ready, document } = setup();

    await ready;

    expect(service.currentLanguage()).toBe('fr-FR');
    expect(service.instant('hello')).toBe('hello fr-FR');
    expect(document.documentElement.lang).toBe('fr-FR');
  });

  it('merges the sources in order, the last one winning', async () => {
    const { service, ready } = setup({
      sources: [
        () => ({ a: { x: 'first', y: 'first' }, b: 'first' }),
        async () => ({ a: { y: 'second', z: 'second' } }),
        () => ({ b: 'third' }),
      ],
    });

    await ready;

    expect(service.instant('a.x')).toBe('first');
    expect(service.instant('a.y')).toBe('second');
    expect(service.instant('a.z')).toBe('second');
    expect(service.instant('b')).toBe('third');
  });

  it('runs the sources in an injection context, in parallel', async () => {
    const started: string[] = [];
    const slow = deferred<object>();
    const { ready } = setup({
      sources: [
        () => {
          started.push(inject(MARKER));
          return slow.promise;
        },
        () => {
          started.push('second');
          return {};
        },
      ],
    });

    await Promise.resolve();
    expect(started).toEqual(['marker', 'second']);

    slow.resolve({});
    await ready;
  });

  it('fails the startup when a source fails', async () => {
    const { ready } = setup({
      sources: [
        () => {
          throw new Error('no file');
        },
      ],
    });

    await expect(ready).rejects.toThrow('no file');
  });

  it('fails the startup without any language', () => {
    expect(() => setup({ languages: [] })).toThrow('at least one language');
  });

  it('starts with the stored language, then the default one, then the first one', async () => {
    expect(setup({ defaultLanguage: 'en-US' }, 'fr-FR').service.currentLanguage()).toBe('fr-FR');

    TestBed.resetTestingModule();
    expect(setup({ defaultLanguage: 'en-US' }).service.currentLanguage()).toBe('en-US');

    TestBed.resetTestingModule();
    expect(setup({ defaultLanguage: undefined }).service.currentLanguage()).toBe('fr-FR');

    TestBed.resetTestingModule();
    expect(setup({ defaultLanguage: 'xx-XX' }, 'yy-YY').service.currentLanguage()).toBe('fr-FR');
  });

  it('switches language, reloads the sources and stores the choice', async () => {
    const { service, ready, storage, document } = setup();
    await ready;

    await service.setLanguage('en-US');

    expect(service.currentLanguage()).toBe('en-US');
    expect(service.instant('hello')).toBe('hello en-US');
    expect(document.documentElement.lang).toBe('en-US');
    expect(storage.get('translation.lang')).toBe('en-US');
  });

  it('keeps the active language until the new translations are loaded', async () => {
    const english = deferred<object>();
    const { service, ready } = setup({
      sources: [(lang) => (lang === 'en-US' ? english.promise : {})],
    });
    await ready;

    const switching = service.setLanguage('en-US');
    await Promise.resolve();

    expect(service.currentLanguage()).toBe('fr-FR');

    english.resolve({});
    await switching;

    expect(service.currentLanguage()).toBe('en-US');
  });

  it('keeps the active language and logs when loading fails', async () => {
    const { service, ready, storage } = setup({
      sources: [
        (lang) => {
          if (lang === 'en-US') throw new Error('404');
          return {};
        },
      ],
    });
    await ready;

    await service.setLanguage('en-US');

    expect(service.currentLanguage()).toBe('fr-FR');
    expect(storage.get('translation.lang')).toBe('fr-FR');
    expect(console.error).toHaveBeenCalled();
  });

  it('lets the last selection win whatever the order of completion', async () => {
    const english = deferred<object>();
    const { service, ready } = setup({
      sources: [(lang) => (lang === 'en-US' ? english.promise : {})],
    });
    await ready;

    const first = service.setLanguage('en-US');
    const second = service.setLanguage('fr-FR');
    await second;
    english.resolve({});
    await first;

    expect(service.currentLanguage()).toBe('fr-FR');
  });

  it('ignores an unknown language with a warning', async () => {
    const { service, ready } = setup();
    await ready;

    await service.setLanguage('xx-XX');

    expect(service.currentLanguage()).toBe('fr-FR');
    expect(console.warn).toHaveBeenCalled();
  });

  it('runs the options function in an injection context', async () => {
    let injected: string | undefined;
    const { service, ready } = setup(() => {
      injected = inject(MARKER);
      return { languages: [{ code: 'en-US' }], sources: [] };
    });

    await ready;

    expect(injected).toBe('marker');
    expect(service.currentLanguage()).toBe('en-US');
  });

  it('registers the locale data of the languages', async () => {
    const { ready } = setup({ languages: [{ code: 'fr-FR', locale: localeFr }] });
    await ready;

    const { formatDate } = await import('@angular/common');

    expect(formatDate(new Date(Date.UTC(2026, 0, 15)), 'MMMM', 'fr-FR', 'UTC')).toBe('janvier');
  });

  it('uses the custom service', async () => {
    class Custom {
      readonly currentLanguage = () => 'custom';
      init = vi.fn(async () => undefined);
    }
    const { ready, service } = setup({ service: Custom as never });

    await ready;

    expect(service).toBeInstanceOf(Custom);
  });

  describe('CURRENT_LOCALE', () => {
    it('defaults to LOCALE_ID without translations', () => {
      TestBed.configureTestingModule({ providers: [{ provide: LOCALE_ID, useValue: 'de-DE' }] });

      expect(TestBed.inject(CURRENT_LOCALE)()).toBe('de-DE');
    });

    it('follows the language of the translation service', async () => {
      const { service, ready } = setup();
      await ready;
      const locale = TestBed.inject(CURRENT_LOCALE);

      expect(locale()).toBe('fr-FR');

      await service.setLanguage('en-US');

      expect(locale()).toBe('en-US');
    });
  });
});

describe('httpSource', () => {
  it('requests <path><language>.json and skips the application interceptors', async () => {
    const intercepted = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([(req, next) => (intercepted(req.url), next(req))])),
        provideHttpClientTesting(),
      ],
    });

    const source = httpSource('lang/');
    const result = TestBed.runInInjectionContext(() => source('fr-FR')) as Observable<object>;

    result.subscribe();
    // The source goes through HttpBackend directly: the testing controller (a backend) sees it, interceptors do not
    TestBed.inject(HttpTestingController).expectOne('lang/fr-FR.json').flush({});
    expect(intercepted).not.toHaveBeenCalled();
  });

  it('defaults to the i18n folder', () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    TestBed.runInInjectionContext(() => (httpSource()('en-US') as Observable<object>).subscribe());

    TestBed.inject(HttpTestingController).expectOne('i18n/en-US.json').flush({});
  });
});
