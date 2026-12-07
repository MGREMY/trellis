import { generated025 } from '../generated-025.testing';
import { migrate } from '../generic-auth';
import { createWorkspace, formatted } from './workspace.testing';

import { addProjectConfiguration, logger, type Tree } from '@nx/devkit';

const CONFIG = 'apps/shop/src/app/app.config.ts';
const MAIN = 'apps/shop/src/main.ts';
const PLATFORM = 'apps/shop/src/app/platform.ts';

/** The workspace of 0.25, with changes to its files. */
function workspace(changes: Record<string, string | ((text: string) => string)> = {}): Tree {
  const tree = createWorkspace(generated025);

  addProjectConfiguration(tree, 'shop', {
    root: 'apps/shop',
    sourceRoot: 'apps/shop/src',
    projectType: 'application',
  });
  addProjectConfiguration(tree, 'ui', { root: 'libs/ui', projectType: 'library' });

  for (const [path, change] of Object.entries(changes)) {
    tree.write(path, typeof change === 'function' ? change(tree.read(path, 'utf-8') ?? '') : change);
  }

  return tree;
}

const warnings = () => vi.mocked(logger.warn).mock.calls.map(([message]) => String(message));

describe('the application', () => {
  beforeEach(() => {
    vi.spyOn(logger, 'warn').mockImplementation(() => undefined);
  });

  afterEach(() => vi.restoreAllMocks());

  describe('authentication', () => {
    it('gives the endpoints of provideAuthConfig to the BFF client', async () => {
      const tree = workspace({
        [CONFIG]: (text) =>
          text.replace('provideAuthConfig()', "provideAuthConfig({ userUrl: '/auth/me', loginUrl: '/auth/login' })"),
      });

      migrate(tree);

      expect(await formatted(tree, PLATFORM)).toContain(
        "export const auth = createAuth({\n  client: bffClient({ userUrl: '/auth/me', loginUrl: '/auth/login' }),\n  parse: AppUserSchema.parse,\n});"
      );
      expect(tree.read(PLATFORM, 'utf-8')).toContain('bffClient, createAuth,');
      expect(warnings()).toEqual([]);
    });

    it('adds bffInterceptor to the interceptors that exist, and keeps a custom anti-forgery configuration', async () => {
      const tree = workspace({
        [CONFIG]: (text) =>
          text
            .replace(
              /provideHttpClient\([\s\S]*?\n {4}\),/,
              `provideHttpClient(
      withInterceptors([loggingInterceptor]),
      withXsrfConfiguration({ headerName: 'X-CSRF', cookieName: 'CSRF' })
    ),`
            )
            .replace(
              "import { provideHttpClient, withXsrfConfiguration } from '@angular/common/http';",
              "import { provideHttpClient, withInterceptors, withXsrfConfiguration } from '@angular/common/http';\nimport { loggingInterceptor } from './logging';"
            ),
      });

      migrate(tree);

      const config = await formatted(tree, CONFIG);
      expect(config).toContain('withInterceptors([loggingInterceptor, bffInterceptor])');
      expect(config).toContain("withXsrfConfiguration({ headerName: 'X-CSRF', cookieName: 'CSRF' })");
      expect(warnings()).toEqual([]);
    });

    it('does not add bffInterceptor twice', () => {
      const tree = workspace({
        [CONFIG]: (text) =>
          text
            .replace(/provideHttpClient\([\s\S]*?\n {4}\),/, 'provideHttpClient(withInterceptors([bffInterceptor])),')
            .replace('provideStorageConfig,', 'bffInterceptor,\n  provideStorageConfig,')
            .replace('withXsrfConfiguration', 'withInterceptors'),
      });

      migrate(tree);

      expect(tree.read(CONFIG, 'utf-8')?.match(/bffInterceptor/g)).toHaveLength(2);
    });

    it('does not set up an authentication for an application that had none', async () => {
      const tree = workspace({
        [CONFIG]: (text) => text.replace('    provideAuthConfig(),\n', '').replace('  provideAuthConfig,\n', ''),
      });

      migrate(tree);

      const config = await formatted(tree, CONFIG);
      expect(config).not.toContain('provideAuth');
      expect(config).not.toContain('bffInterceptor');
      expect(config).toContain('withXsrfConfiguration');
      expect(tree.read(PLATFORM, 'utf-8')).not.toContain('createAuth');
      expect(tree.read(PLATFORM, 'utf-8')).toContain('createConfig');
    });
  });

  describe('translations', () => {
    it('keeps the languages and the path of provideTranslationConfig', async () => {
      const tree = workspace({
        [CONFIG]: (text) =>
          text
            .replace(
              'provideTranslationConfig()',
              `provideTranslationConfig({ languages: [{ code: 'de-DE', locale: localeDe }], path: 'assets/i18n/' })`
            )
            .replace(
              'import { provideNgIconsConfig }',
              "import localeDe from '@angular/common/locales/de';\nimport { provideNgIconsConfig }"
            ),
      });

      migrate(tree);

      const config = await formatted(tree, CONFIG);
      expect(config).toContain("languages: [{ code: 'de-DE', locale: localeDe }]");
      expect(config).toContain("sources: [httpSource('assets/i18n/')]");
      expect(config).not.toContain('localeEn');
    });
  });

  describe('what it leaves untouched', () => {
    it('leaves the whole application when a service of provideAuthConfig is set', () => {
      const tree = workspace({
        [CONFIG]: (text) => text.replace('provideAuthConfig()', 'provideAuthConfig({ service: MyAuth })'),
      });
      const before = tree.read(CONFIG, 'utf-8');

      migrate(tree);

      expect(tree.read(CONFIG, 'utf-8')).toBe(before);
      expect(tree.exists(PLATFORM)).toBe(false);
      expect(tree.read(MAIN, 'utf-8')).toBe(generated025[MAIN]);
      expect(tree.read('apps/shop/public/assets/config.json', 'utf-8')).toBe(
        generated025['apps/shop/public/assets/config.json']
      );
      expect(tree.read('dependency-cruiser.mjs', 'utf-8')).toBe(generated025['dependency-cruiser.mjs']);
      expect(warnings().join('\n')).toContain(
        'apps/shop/src/app/app.config.ts:43 provideAuthConfig has other options than literal userUrl and loginUrl'
      );
    });

    it.each([
      ['a service of provideConfig', 'provideConfig()', 'provideConfig({ service: MyConfig })'],
      ['an options object that is not literal', 'provideTranslationConfig()', 'provideTranslationConfig(options)'],
      [
        'a custom service of the translations',
        'provideTranslationConfig()',
        'provideTranslationConfig({ service: My })',
      ],
      [
        'an environment that is not given by value',
        'provideEnvironmentConfig({ value: environment })',
        'provideEnvironmentConfig(options)',
      ],
    ])('leaves the application with %s', (_, from, to) => {
      const tree = workspace({ [CONFIG]: (text) => text.replace(from, to) });
      const before = tree.read(CONFIG, 'utf-8');

      migrate(tree);

      expect(tree.read(CONFIG, 'utf-8')).toBe(before);
      expect(tree.exists(PLATFORM)).toBe(false);
      expect(warnings().length).toBeGreaterThan(0);
    });

    it('leaves the application when it already has a platform.ts', () => {
      const tree = workspace({ [PLATFORM]: '// mine\n' });

      migrate(tree);

      expect(tree.read(PLATFORM, 'utf-8')).toBe('// mine\n');
      expect(tree.read(CONFIG, 'utf-8')).toBe(generated025[CONFIG]);
      expect(warnings().join('\n')).toContain('apps/shop/src/app/platform.ts already exists');
    });

    it('leaves the application when main.ts does not load the runtime configuration', () => {
      const tree = workspace({ [MAIN]: "import './app/app';\n" });

      migrate(tree);

      expect(tree.read(CONFIG, 'utf-8')).toBe(generated025[CONFIG]);
      expect(warnings().join('\n')).toContain('main.ts does not call loadRuntimeConfig');
    });

    it('leaves the rule of dependency-cruiser when an application was left, since app.config.ts reads the environment', () => {
      const tree = workspace({
        [CONFIG]: (text) => text.replace('provideConfig()', 'provideConfig({ service: MyConfig })'),
      });

      migrate(tree);

      expect(tree.read('dependency-cruiser.mjs', 'utf-8')).toBe(generated025['dependency-cruiser.mjs']);
    });

    it('leaves a config.json that is not a JSON object, with a warning', () => {
      const tree = workspace({ 'apps/shop/public/assets/config.json': '[1]' });

      migrate(tree);

      expect(tree.read('apps/shop/public/assets/config.json', 'utf-8')).toBe('[1]');
      expect(warnings().join('\n')).toContain('apps/shop/public/assets/config.json is not a JSON object');
    });

    it('is a no-op for a workspace without the 0.25 setup', () => {
      const tree = createWorkspace({ 'apps/x/src/a.ts': 'export const a = 1;\n' });

      migrate(tree);

      expect(tree.read('apps/x/src/a.ts', 'utf-8')).toBe('export const a = 1;\n');
      expect(warnings()).toEqual([]);
    });
  });

  describe('CONFIG_SERVICE', () => {
    const app = `
import { CONFIG_SERVICE } from '@mgremy/core';
import { inject, Injectable } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class Api {
  private readonly _url = inject(CONFIG_SERVICE).apiUrl;
  private readonly _config = inject(CONFIG_SERVICE);
}
`;

    it('reads the configuration with injectConfig() in the application', async () => {
      const tree = workspace({ 'apps/shop/src/app/api/api.ts': app });

      migrate(tree);

      const api = await formatted(tree, 'apps/shop/src/app/api/api.ts');
      expect(api).toContain("import { injectConfig } from '../platform';");
      expect(api).toContain('private readonly _url = injectConfig().apiUrl;');
      expect(api).toContain('private readonly _config = injectConfig();');
      expect(api).not.toContain('CONFIG_SERVICE');
      expect(warnings()).toEqual([]);
    });

    it('warns about a library, and about the other uses in the application', () => {
      const tree = workspace({
        'libs/ui/src/lib/api.ts': app,
        'apps/shop/src/app/api/api.spec.ts': `
import { CONFIG_SERVICE } from '@mgremy/core';

export const provider = { provide: CONFIG_SERVICE, useValue: { apiUrl: '/x' } };
`,
      });

      migrate(tree);

      expect(tree.read('libs/ui/src/lib/api.ts', 'utf-8')).toBe(app);
      expect(tree.read('apps/shop/src/app/api/api.spec.ts', 'utf-8')).toContain('CONFIG_SERVICE');
      const messages = warnings().join('\n');
      expect(messages).toContain('libs/ui/src/lib/api.ts:2 CONFIG_SERVICE no longer exists in @mgremy/core');
      expect(messages).toContain('apps/shop/src/app/api/api.spec.ts:2 CONFIG_SERVICE no longer exists');
    });
  });
});
