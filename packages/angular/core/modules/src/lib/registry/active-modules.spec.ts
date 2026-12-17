import { nextTask, setupModules, startModules, testModule } from '../testing';
import { injectActiveModules } from './active-modules';

import { AUTH_SERVICE } from '@mgremy/core/auth';

import { TestBed } from '@angular/core/testing';

const modules = [testModule('blogs'), testModule('posts', { requires: ['blogs'] })];

const inject = () => TestBed.runInInjectionContext(injectActiveModules);
const ids = () =>
  inject()
    .modules()
    .map(({ id }) => id);

describe('provideAppModules and injectActiveModules', () => {
  let warn: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    warn = vi.spyOn(console, 'warn').mockImplementation(() => undefined);
  });

  afterEach(() => vi.restoreAllMocks());

  it.each([
    { enabled: [], active: [] },
    { enabled: ['blogs'], active: ['blogs'] },
    { enabled: ['posts'], active: [] },
    { enabled: ['blogs', 'posts'], active: ['blogs', 'posts'] },
  ])('activates $active when the back enables $enabled', async ({ enabled, active }) => {
    await startModules({ modules, enabled });

    expect(ids()).toEqual(active);
    expect(inject().isActive('posts')).toBe(active.includes('posts'));
    expect(warn).not.toHaveBeenCalled();
  });

  it('starts without any module in the build', async () => {
    await startModules({ modules: [] });

    expect(ids()).toEqual([]);
  });

  it('warns about a module of the back missing from the build', async () => {
    await startModules({ modules, enabled: ['blogs', 'billing'] });

    expect(ids()).toEqual(['blogs']);
    expect(warn).toHaveBeenCalledExactlyOnceWith(expect.stringContaining('billing'));
  });

  it('loads the list once', async () => {
    const { http } = await startModules({ modules });

    await Promise.all([inject().whenReady(), inject().whenReady()]);

    http.verify();
  });

  it('works without authentication', async () => {
    await startModules({ modules, withAuth: false });

    expect(ids()).toEqual(['blogs', 'posts']);
  });

  it('fails the startup when the list cannot be loaded, without activating anything', async () => {
    const { http, started } = setupModules({ modules });
    const failure = expect(started).rejects.toMatchObject({ status: 500 });

    await nextTask();
    http.expectOne('/api/modules').flush(null, { status: 500, statusText: 'Server Error' });

    await failure;
    expect(ids()).toEqual([]);
  });

  it('fails the startup when the answer is not a list of ids', async () => {
    const { http, started } = setupModules({ modules });
    const failure = expect(started).rejects.toThrow();

    await nextTask();
    http.expectOne('/api/modules').flush({ modules: ['blogs'] });

    await failure;
    expect(ids()).toEqual([]);
  });

  it('refuses two modules with the same id', async () => {
    const { started } = setupModules({ modules: [testModule('blogs'), testModule('blogs')] });

    await expect(started).rejects.toThrow(/same id \(blogs\)/);
  });

  it('refuses translations without a translation service', async () => {
    const { started } = setupModules({
      modules: [testModule('blogs', { translations: { en: () => Promise.resolve({}) } })],
    });

    await expect(started).rejects.toThrow(/provideTranslation\(\) is missing, needed by blogs/);
  });

  it('has no module for an anonymous user, then follows the session', async () => {
    const { http, answer } = await startModules({ modules, permissions: null });
    const auth = TestBed.inject(AUTH_SERVICE);

    http.expectNone('/api/modules');
    expect(ids()).toEqual([]);

    await auth.login();
    const ready = inject().whenReady();
    await answer(['blogs']);
    await ready;
    expect(ids()).toEqual(['blogs']);

    await auth.logout();
    expect(ids()).toEqual([]);

    await auth.login();
    TestBed.tick();
    const readyAgain = inject().whenReady();
    await answer(['blogs', 'posts']);
    await readyAgain;
    expect(ids()).toEqual(['blogs', 'posts']);
  });
});
