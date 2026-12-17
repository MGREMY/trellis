import { injectNav } from '../navigation/nav';
import { nextTask, testModule } from '../testing';
import { injectActiveModules } from './active-modules';
import { AppModule } from './app-module';
import { moduleSources } from './module-sources';
import { provideAppModules } from './provide-app-modules';

import { STORAGE_SERVICE, TRANSLATION_SERVICE } from '@mgremy/core';
import { bffInterceptor, createAuth, createAuthorization } from '@mgremy/core/auth';
import { provideTranslation } from '@mgremy/core/translation';

import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationInitStatus, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';

/** The whole startup, with the real services; only the answers of the back are fake. */
function setup(modules: AppModule[], { modulesFirst = true } = {}) {
  const auth = createAuth();
  const { provideAuthorization } = createAuthorization(auth, {
    permissions: () => inject(HttpClient).get<string[]>('/api/roles/me/permissions'),
  });
  const providers = [
    provideAppModules({ modules }),
    provideAuthorization(),
    auth.provideAuth(),
    provideTranslation(() => ({
      languages: [{ code: 'fr-FR' }, { code: 'en-US' }],
      sources: [() => ({ title: 'app', blogs: { kept: 'app' } }), ...moduleSources()],
    })),
  ];

  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([bffInterceptor])),
      provideHttpClientTesting(),
      {
        provide: STORAGE_SERVICE,
        useValue: { getItem: () => undefined, setItem: () => undefined },
      },
      modulesFirst ? providers : providers.reverse(),
    ],
  });

  const started = TestBed.inject(ApplicationInitStatus).donePromise;
  const http = TestBed.inject(HttpTestingController);

  return {
    started,
    http,
    translations: TestBed.inject(TRANSLATION_SERVICE),
    start: async (enabled = modules.map(({ id }) => id)) => {
      http.expectNone('/api/modules');
      http
        .expectOne('/bff/user')
        .flush({ sub: '1', name: 'Jane', email: null, logoutUrl: '/bff/logout' });
      await nextTask();
      http.expectOne('/api/modules').flush(enabled);
      http.expectOne('/api/roles/me/permissions').flush(['blogs:read']);
      await started;
      http.verify();
    },
  };
}

const json = (content: object) => vi.fn(() => Promise.resolve({ default: content }));

describe('moduleSources', () => {
  let warn: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    warn = vi.spyOn(console, 'warn').mockImplementation(() => undefined);
  });

  afterEach(() => vi.restoreAllMocks());

  it.each([true, false])(
    'starts with the authentication, the authorization and the translations (modules first: %s)',
    async (modulesFirst) => {
      const { start, translations } = setup(
        [
          testModule('blogs', {
            requirement: { permissions: 'blogs:read' },
            nav: [{ label: 'blogs.title', path: 'blogs' }],
            translations: { 'fr-FR': json({ title: 'Les blogs' }) },
          }),
        ],
        { modulesFirst }
      );

      await start();

      const [item] = TestBed.runInInjectionContext(injectNav)();
      expect(translations.instant(item.label)).toBe('Les blogs');
      expect(translations.instant('title')).toBe('app');
      expect(translations.instant('blogs.kept')).toBe('app');
    }
  );

  it('starts for an anonymous user, without any module', async () => {
    const french = json({ title: 'Les blogs' });
    const { http, started, translations } = setup([
      testModule('blogs', { translations: { 'fr-FR': french } }),
    ]);

    http.expectOne('/bff/user').flush(null, { status: 401, statusText: 'Unauthorized' });
    await started;

    http.verify();
    expect(french).not.toHaveBeenCalled();
    expect(translations.instant('title')).toBe('app');
    expect(TestBed.runInInjectionContext(injectActiveModules).modules()).toEqual([]);
  });

  it('loads the language of the active modules only, and the new one when it changes', async () => {
    const french = json({ title: 'Les blogs' });
    const english = vi.fn(() => Promise.resolve({ title: 'The blogs' }));
    const off = json({ title: 'off' });
    const { start, translations } = setup([
      testModule('blogs', { translations: { 'fr-FR': french, 'en-US': english } }),
      testModule('off', { translations: { 'fr-FR': off, 'en-US': off } }),
      testModule('silent'),
    ]);

    await start(['blogs', 'silent']);
    expect(translations.instant('blogs.title')).toBe('Les blogs');
    expect(english).not.toHaveBeenCalled();

    await translations.setLanguage('en-US');
    expect(translations.instant('blogs.title')).toBe('The blogs');
    expect(off).not.toHaveBeenCalled();
    expect(warn).not.toHaveBeenCalled();
  });

  it('falls back on the first language of a module with a warning', async () => {
    const { start, translations } = setup([
      testModule('blogs', {
        translations: { 'en-US': json({ title: 'The blogs' }), de: json({ title: 'Die Blogs' }) },
      }),
      testModule('empty', { translations: {} }),
    ]);

    await start();

    expect(translations.instant('blogs.title')).toBe('The blogs');
    expect(warn).toHaveBeenCalledWith(expect.stringMatching(/"blogs".*"fr-FR".*"en-US"/));
  });

  it('fails the startup when the active modules cannot be loaded', async () => {
    const { http, started } = setup([testModule('blogs', { translations: { 'fr-FR': json({}) } })]);
    const failure = expect(started).rejects.toMatchObject({ status: 500 });

    http
      .expectOne('/bff/user')
      .flush({ sub: '1', name: 'Jane', email: null, logoutUrl: '/bff/logout' });
    await nextTask();
    http.expectOne('/api/modules').flush(null, { status: 500, statusText: 'Server Error' });
    http.expectOne('/api/roles/me/permissions').flush([]);

    await failure;
  });
});
