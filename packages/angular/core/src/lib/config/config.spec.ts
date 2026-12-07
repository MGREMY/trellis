import { createConfig } from './config';

import { TestBed } from '@angular/core/testing';
import * as z from 'zod';

const schema = z.object({
  apiUrl: z.string(),
  defaultLanguage: z.string(),
  features: z.object({ search: z.boolean() }).default({ search: false }),
});
const environment = { apiUrl: '/api', defaultLanguage: 'en-US', features: { search: false } };

function mockFetch(body: unknown, status = 200) {
  const fetchMock = vi.fn(async () => new Response(JSON.stringify(body), { status }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('createConfig', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('prefers the runtime values that are set', async () => {
    mockFetch({ apiUrl: '/api/v2', defaultLanguage: 'fr-FR' });
    const { loadConfig } = createConfig({ schema, environment });

    const config = await loadConfig();

    expect(config.apiUrl).toBe('/api/v2');
    expect(config.defaultLanguage).toBe('fr-FR');
  });

  it('keeps the environment value for placeholders left as is and empty values', async () => {
    mockFetch({ apiUrl: '${APP_API_URL}', defaultLanguage: '' });
    const { loadConfig } = createConfig({ schema, environment });

    const config = await loadConfig();

    expect(config.apiUrl).toBe('/api');
    expect(config.defaultLanguage).toBe('en-US');
  });

  it('treats a string holding a placeholder anywhere as unreplaced', async () => {
    mockFetch({ apiUrl: 'https://${HOST}/api' });
    const { loadConfig } = createConfig({ schema, environment });

    expect((await loadConfig()).apiUrl).toBe('/api');
  });

  it('keeps the environment value of a key missing from the runtime file', async () => {
    mockFetch({});
    const { loadConfig } = createConfig({ schema, environment });

    expect((await loadConfig()).apiUrl).toBe('/api');
  });

  it('merges nested objects key by key', async () => {
    mockFetch({ features: { search: true } });
    const { loadConfig } = createConfig({ schema, environment });

    expect((await loadConfig()).features.search).toBe(true);
  });

  it('validates the merged result once', async () => {
    mockFetch({ apiUrl: 42 });
    const { loadConfig } = createConfig({ schema, environment });

    await expect(loadConfig()).rejects.toThrow();
  });

  it('rejects when the file cannot be loaded', async () => {
    mockFetch({}, 404);
    const { loadConfig } = createConfig({ schema, environment });

    await expect(loadConfig()).rejects.toThrow('HTTP 404');
  });

  it('loads the given url without cache', async () => {
    const fetchMock = mockFetch({});
    const { loadConfig } = createConfig({ schema, environment });

    await loadConfig('/custom.json');

    expect(fetchMock).toHaveBeenCalledWith('/custom.json', { cache: 'no-cache' });
  });

  it('deep-freezes the configuration', async () => {
    mockFetch({});
    const { loadConfig } = createConfig({ schema, environment });

    const config = await loadConfig();

    expect(Object.isFrozen(config)).toBe(true);
    expect(Object.isFrozen(config.features)).toBe(true);
  });

  it('provides the configuration to injectConfig', async () => {
    mockFetch({ apiUrl: '/api/v2' });
    const { loadConfig, provideConfig, injectConfig } = createConfig({ schema, environment });
    const config = await loadConfig();

    TestBed.configureTestingModule({ providers: [provideConfig(config)] });

    expect(TestBed.runInInjectionContext(() => injectConfig())).toBe(config);
  });
});
