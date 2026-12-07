import { provideFakeBack } from '../fake-back/provide-fake-back';
import { App } from './app';
import { appConfig } from './app.config';
import { bootstrap } from './bootstrap';

import { HttpClient } from '@angular/common/http';
import { ApplicationRef, mergeApplicationConfig } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { Router } from '@angular/router';
import { NOTIFICATION_STREAM, provideConfig } from '@sandbox/platform';
import { firstValueFrom, Subject } from 'rxjs';

import { readFile } from 'node:fs/promises';
import { join } from 'node:path';

const PUBLIC = join(import.meta.dirname, '../../public');
const BLOG = '/blogs/00000001-0000-4000-8000-000000000001';

const config = { apiUrl: '/api', defaultLanguage: 'en-US', fakeBack: true };

let app: ApplicationRef | undefined;

/** Serves the assets of the application, as the dev server does, and what a test adds */
function stubNetwork(answers: Record<string, () => Response> = {}): void {
  vi.stubGlobal('fetch', async (input: string | Request) => {
    const url = typeof input === 'string' ? input : input.url;
    const path = new URL(url, document.baseURI).pathname;
    const answer = answers[path];
    if (answer) return answer();

    const content = await readFile(join(PUBLIC, path.replace('/app/', '')), 'utf8');
    return new Response(content, { headers: { 'Content-Type': 'application/json' } });
  });
}

/** Starts the real application on the simulated backend */
async function start(url: string, query = '') {
  const pushed = new Subject<unknown>();
  const connected = new Subject<void>();
  history.replaceState(null, '', `/app${url}`);
  stubNetwork();

  app = await bootstrapApplication(
    App,
    mergeApplicationConfig(appConfig, {
      providers: [
        provideConfig(config),
        provideFakeBack(query),
        { provide: NOTIFICATION_STREAM, useValue: { messages: pushed, connected } },
      ],
    })
  );
  await app.whenStable();

  return { connected, pushed, router: app.injector.get(Router) };
}

const text = (selector: string) => document.querySelector(selector)?.textContent?.trim();
const texts = (selector: string) =>
  [...document.querySelectorAll(selector)].map((element) => element.textContent?.trim());
const nav = () => texts('app-shell-nav a').slice(1);
const button = (label: string) => {
  const found = [...document.querySelectorAll('button')].find(
    (element) =>
      element.textContent?.trim() === label || element.getAttribute('aria-label')?.startsWith(label)
  );
  if (!found) throw new Error(`No button "${label}"`);

  return found;
};
const type = (selector: string, value: string) => {
  const field = document.querySelector<HTMLInputElement>(selector);
  if (!field) throw new Error(`No field ${selector}`);

  field.value = value;
  field.dispatchEvent(new Event('input', { bubbles: true }));
};
const until = (assertion: () => void) => vi.waitFor(assertion, { timeout: 3000 });

describe('application', () => {
  beforeEach(() => {
    localStorage.clear();
    document.head.innerHTML = '<base href="/app/">';
    document.body.innerHTML = '<app-root></app-root>';
  });

  afterEach(() => {
    app?.destroy();
    app = undefined;
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  describe.each([
    { modules: '', entries: [], blogs: false, posts: false },
    { modules: 'blogs', entries: ['All blogs', 'New blog'], blogs: true, posts: false },
    // Inactive: it requires blogs
    { modules: 'posts', entries: [], blogs: false, posts: false },
    {
      modules: 'blogs,posts',
      entries: ['All blogs', 'New blog', 'Posts'],
      blogs: true,
      posts: true,
    },
  ])('with the modules "$modules"', ({ modules, entries, blogs, posts }) => {
    const query = `?modules=${modules}`;

    it('starts and shows their navigation', async () => {
      await start('/', query);

      expect(text('h1')).toBe('Welcome');
      expect(nav()).toEqual(entries);
    });

    it.each([
      { url: '/blogs', title: 'Blogs', active: blogs },
      { url: '/posts', title: 'Posts', active: posts },
      { url: `${BLOG}/posts`, title: 'Table of contents', active: posts },
    ])('$url is a page or a 404', async ({ url, title, active }) => {
      await start(url, query);

      await until(() => expect(text('h1')).toBe(active ? title : 'Page not found'));
      expect(location.pathname).toBe(`/app${url}`);
    });
  });

  it.each([
    { modules: 'blogs', tabs: ['Overview'], link: false },
    { modules: 'blogs,posts', tabs: ['Overview', 'Posts'], link: true },
  ])('a blog shows what posts adds to it, with "$modules"', async ({ modules, tabs, link }) => {
    await start(BLOG, `?modules=${modules}`);
    await until(() => expect(text('h1')).toBe('Angular 1'));

    expect(texts('[role=tab]')).toEqual(tabs);
    expect(document.querySelector('dd a') !== null).toBe(link);
  });

  it('loads the tab of posts when it is opened', async () => {
    await start(BLOG);
    await until(() => expect(texts('[role=tab]')).toContain('Posts'));
    expect(document.querySelector('app-blog-posts-tab')).toBeNull();

    button('Posts').click();

    await until(() => expect(texts('app-blog-posts-tab li')).toHaveLength(3));
  });

  it('shows the path to the page, with the name of the blog', async () => {
    await start(`${BLOG}/edit`);

    await until(() =>
      expect(texts('app-shell-breadcrumb li:not([data-mg-slot=breadcrumb-separator])')).toEqual([
        'Home',
        'Blogs',
        'Angular 1',
        'Edit the blog',
      ])
    );
  });

  describe('permissions', () => {
    it('shows the forbidden page, at the same URL, without the right to a module', async () => {
      await start('/blogs', '?permissions=posts:read');

      expect(text('h1')).toBe('Access denied');
      expect(location.pathname).toBe('/app/blogs');
      expect(nav()).toEqual(['Posts']);
    });

    it('hides and refuses what needs a stricter right', async () => {
      await start('/blogs/new', '?permissions=blogs:read');

      expect(text('h1')).toBe('Access denied');
      expect(nav()).toEqual(['All blogs']);
    });
  });

  it('saves a blog although the first CSRF token is refused', async () => {
    const { router } = await start('/blogs/new');
    await until(() => expect(document.querySelector('form')).not.toBeNull());

    type('form input', 'Painting');
    button('Save').click();

    await until(() => expect(text('h1')).toBe('Painting'));
    expect(router.url).toMatch(/^\/blogs\/[0-9a-f-]{36}$/);
  });

  it('shows the missing fields instead of saving', async () => {
    await start('/blogs/new');
    await until(() => expect(document.querySelector('form')).not.toBeNull());

    button('Save').click();

    await until(() =>
      expect(text('[data-mg-slot=error][data-validator=fail][data-dirty]')).toBe(
        'This field is required'
      )
    );
  });

  it('shows on its field the error of a name already taken', async () => {
    // A failed request is logged on purpose
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    await start('/blogs/new');
    await until(() => expect(document.querySelector('form')).not.toBeNull());

    type('form input', 'Angular 1');
    button('Save').click();

    await until(() =>
      expect(text('[data-mg-slot=error][data-validator=fail]')).toBe(
        'Another blog already has this name'
      )
    );
    expect(button('Save').disabled).toBe(false);
    expect(document.querySelector('app-toast-message')).toBeNull();
  });

  describe('search', () => {
    const groups = () =>
      [...document.querySelectorAll('app-search-group')].map((group) => [
        group.querySelector('h3')?.textContent?.trim(),
        group.querySelectorAll('a').length,
      ]);

    it('asks every active module, then only the current one', async () => {
      await start('/blogs');
      type('[type=search]', 'angular');
      await until(() =>
        expect(groups()).toEqual([
          ['Blogs', 5],
          ['Posts', 5],
        ])
      );

      button('In this module').click();

      await until(() => expect(groups()).toEqual([['Blogs', 7]]));
    });

    it('does not offer the current module on a page outside the modules', async () => {
      await start('/', '?modules=blogs');
      type('[type=search]', 'angular 1');

      await until(() => expect(groups()).toEqual([['Blogs', 2]]));
      expect(() => button('In this module')).toThrow();
    });
  });

  describe('notifications', () => {
    const envelope = {
      id: '00000009-0000-4000-8000-000000000001',
      createdAt: '2026-12-06T10:00:00+01:00',
      persistent: true,
    };
    const unread = () => text('[data-testid=unread-count]');
    const published = {
      ...envelope,
      module: 'posts',
      type: 'post-published',
      payload: { blogId: BLOG.slice('/blogs/'.length), title: 'Hello' },
    };

    it('gives a new one to its module, then shows a toast and the bell', async () => {
      const { pushed } = await start('/');
      await until(() => expect(unread()).toBe('1'));

      pushed.next(published);

      await until(() => expect(text('app-toast-message')).toBe('“Hello” has been published'));
      expect(document.querySelector('app-toast-message a')?.getAttribute('href')).toBe(
        `/app${BLOG}`
      );
      expect(unread()).toBe('2');
    });

    it('reads the list again at each connection, for those sent before it', async () => {
      const { connected } = await start('/');
      await until(() => expect(unread()).toBe('1'));
      const http = app?.injector.get(HttpClient);
      await firstValueFrom(http!.post('/api/blogs', { name: 'Created elsewhere' }));

      connected.next();

      await until(() => expect(unread()).toBe('2'));
    });

    it('never puts in the bell one that is not persistent', async () => {
      const { pushed } = await start('/');
      await until(() => expect(unread()).toBe('1'));

      pushed.next({
        ...envelope,
        module: 'blogs',
        type: 'export-ready',
        payload: {},
        persistent: false,
      });

      await until(() => expect(text('app-toast-message')).toBe('The export of the blogs is ready'));
      expect(unread()).toBe('1');
    });

    it('ignores the module that is not active', async () => {
      const { pushed } = await start('/', '?modules=blogs');

      pushed.next(published);
      pushed.next({ ...envelope, module: 'blogs', type: 'export-ready', payload: {} });

      await until(() =>
        expect(texts('app-toast-message')).toEqual(['The export of the blogs is ready'])
      );
    });

    it('marks one as read', async () => {
      await start('/');
      await until(() => expect(unread()).toBe('1'));

      button('Notifications').click();
      await until(() => button('Mark as read'));
      button('Mark as read').click();

      await until(() => expect(unread()).toBeUndefined());
    });
  });

  it('follows the language', async () => {
    await start('/blogs');

    button('Language').click();
    await until(() => expect(texts('[role=menuitemradio]')).toHaveLength(2));
    document.querySelector<HTMLElement>('[role=menuitemradio][lang=fr-FR]')?.click();

    await until(() => expect(nav()).toEqual(['Tous les blogs', 'Nouveau blog', 'Articles']));
    expect(text('app-shell-breadcrumb a')).toBe('Accueil');
  });
});

describe('bootstrap', () => {
  const json =
    (body: unknown, status = 200) =>
    () =>
      new Response(JSON.stringify(body), {
        status,
        headers: { 'Content-Type': 'application/json' },
      });
  const user = { sub: 'jane', name: 'Jane', email: null, logoutUrl: '/bff/logout' };

  beforeEach(() => {
    localStorage.clear();
    document.head.innerHTML = '<base href="/app/">';
    document.body.innerHTML = '<app-root></app-root>';
    history.replaceState(null, '', '/app/');
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it('starts on the simulated backend when the configuration asks for it', async () => {
    stubNetwork({ '/app/assets/config.json': json({ fakeBack: true }) });

    const started = await bootstrap();
    await started?.whenStable();

    expect(text('h1')).toBe('Welcome');
    started?.destroy();
  });

  it.each([
    ['the modules', { '/api/modules': json({}, 500) }],
    ['the permissions', { '/api/roles/me/permissions': json({}, 500) }],
    ['the configuration', { '/app/assets/config.json': json({}, 500) }],
  ])('tells the user that it cannot start without %s', async (_, failure) => {
    const log = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    stubNetwork({
      '/bff/user': json(user),
      '/api/modules': json([]),
      '/api/roles/me/permissions': json([]),
      ...failure,
    });

    expect(await bootstrap()).toBeUndefined();

    expect(text('[role=alert]')).toBe(
      'The application could not be started. Please try again later.'
    );
    expect(document.querySelector('app-root')).toBeNull();
    expect(log).toHaveBeenCalled();
  });
});
