import {
  createBlogs,
  createNotifications,
  createPosts,
  FakeBlog,
  FakeNotification,
} from './fake-data';

import { filter, map, merge, Observable, Subject, timer } from 'rxjs';

/** Answer of the fake server: a problem (RFC 9457) from status 400 */
export interface FakeAnswer {
  readonly status: number;
  readonly body?: unknown;
}

interface PaginationBody {
  pageNumber: number;
  pageSize: number;
  sortRequests?: { propertyName: string; isDescending: boolean }[];
  filterRequests?: { propertyName: string; filterOperator: number; value: string }[];
}

const FIRST_PUSH = 5_000;
const PUSH_INTERVAL = 30_000;
const NAME_MAX_LENGTH = 50;
const CONTAINS = 6;

const ok = (body?: unknown): FakeAnswer => ({ status: 200, body });
const problem = (status: number, code?: string, more: object = {}): FakeAnswer => ({
  status,
  body: {
    type: `https://httpstatuses.io/${status}`,
    title: 'Error',
    status,
    code,
    traceId: crypto.randomUUID(),
    ...more,
  },
});

/** The BFF and the API, in memory: everything is lost when the page is reloaded */
export class FakeServer {
  private readonly _blogs = createBlogs();
  private readonly _posts = createPosts(this._blogs);
  private readonly _notifications = createNotifications(this._blogs);
  private readonly _pushed = new Subject<FakeNotification>();

  // The first write is refused, as with a token that has expired: the application must send it again
  private _csrfTokenExpired = true;
  private _userLoads = 0;

  /** Notifications pushed in real time: those of the writes, and one from time to time */
  readonly notifications: Observable<unknown> = merge(
    this._pushed,
    timer(FIRST_PUSH, PUSH_INTERVAL).pipe(map((index) => this._periodicNotification(index)))
  ).pipe(filter(({ module }) => this._modules.includes(module)));

  constructor(
    private readonly _modules: readonly string[],
    private readonly _permissions: readonly string[]
  ) {}

  answer(method: string, url: string, body: unknown): FakeAnswer {
    const { pathname, searchParams } = new URL(url, 'http://fake');
    const [root, resource, ...path] = pathname.split('/').filter(Boolean);

    if (root === 'bff') return this._bff(resource);

    if (!['GET', 'QUERY'].includes(method) && this._csrfTokenExpired) {
      return problem(403, 'csrf_token_invalid');
    }

    switch (resource) {
      case 'modules':
        return ok(this._modules);
      case 'roles':
        return path.join('/') === 'me/permissions' ? ok(this._permissions) : problem(404);
      case 'notifications':
        return this._answerNotifications(method, path);
      case 'blogs':
      case 'posts':
        if (!this._modules.includes(resource)) return problem(404);
        if (!this._permissions.includes(`${resource}:read`)) return problem(403);

        return resource === 'blogs'
          ? this._answerBlogs(method, path, body)
          : this._answerPosts(method, searchParams, body);
      default:
        return problem(404);
    }
  }

  private _bff(resource: string): FakeAnswer {
    if (resource !== 'user') return problem(404);

    // Loading the user renews the token
    this._csrfTokenExpired = this._userLoads++ === 0;

    return ok({
      sub: 'jane',
      name: 'Jane Doe',
      email: 'jane@example.com',
      // There is no session to end: the application starts again
      logoutUrl: document.baseURI,
    });
  }

  private _answerNotifications(method: string, [id, action]: string[]): FakeAnswer {
    if (method === 'GET') {
      return ok(this._notifications.filter(({ module }) => this._modules.includes(module)));
    }

    const notification = this._notifications.find((item) => item.id === id);
    if (method !== 'PUT' || action !== 'read' || !notification) return problem(404, 'not_found');

    notification.isRead = true;
    return { status: 204 };
  }

  private _answerBlogs(method: string, [id, child]: string[], body: unknown): FakeAnswer {
    if (id === undefined) {
      if (method === 'QUERY') return this._page(this._blogs, body as PaginationBody);
      if (method === 'POST') return this._saveBlog(undefined, body as Partial<FakeBlog>);
      return problem(405);
    }

    const blog = this._blogs.find((item) => item.id === id);
    if (!blog) return problem(404, 'blogs.not_found');

    if (child === 'posts') {
      return this._modules.includes('posts')
        ? ok(this._posts.filter(({ blogId }) => blogId === id))
        : problem(404);
    }

    if (method === 'PUT') return this._saveBlog(blog, body as Partial<FakeBlog>);

    return ok(this._toResponse(blog));
  }

  private _answerPosts(method: string, params: URLSearchParams, body: unknown): FakeAnswer {
    if (method === 'QUERY') return this._page(this._posts, body as PaginationBody);

    const blogId = params.get('blogId');

    return this._blogs.some(({ id }) => id === blogId)
      ? ok(this._posts.filter((post) => post.blogId === blogId))
      : problem(404, 'posts.blog_not_found');
  }

  private _saveBlog(existing: FakeBlog | undefined, input: Partial<FakeBlog>): FakeAnswer {
    if (!this._permissions.includes('blogs:write')) return problem(403);

    const name = input.name?.trim() ?? '';

    if (!name || name.length > NAME_MAX_LENGTH) {
      const error = name
        ? { pointer: '/name', code: 'max_length', params: { maxLength: NAME_MAX_LENGTH } }
        : { pointer: '/name', code: 'required' };
      return problem(400, 'validation_failed', { errors: [error] });
    }
    if (this._blogs.some((blog) => blog !== existing && blog.name === name)) {
      return problem(409, 'blogs.name_taken', { params: { name } });
    }

    const description = input.description ?? null;

    if (existing) {
      Object.assign(existing, { name, description });
      return ok(this._toResponse(existing));
    }

    const blog = { id: crypto.randomUUID(), name, description, createdAt: now() };
    this._blogs.push(blog);
    this._push('blogs', 'blog-created', { blogId: blog.id, name });

    return { status: 201, body: this._toResponse(blog) };
  }

  /** The number of posts comes from an optional module: the field is absent without it */
  private _toResponse(blog: FakeBlog): object {
    if (!this._modules.includes('posts')) return blog;

    return { ...blog, postCount: this._posts.filter(({ blogId }) => blogId === blog.id).length };
  }

  private _page(items: readonly object[], request: PaginationBody): FakeAnswer {
    const { pageNumber, pageSize, sortRequests = [], filterRequests = [] } = request;
    const names = [...sortRequests, ...filterRequests].map(({ propertyName }) => propertyName);

    if (
      pageNumber < 1 ||
      names.some((name) => !(name in items[0])) ||
      filterRequests.some(({ filterOperator }) => filterOperator !== CONTAINS)
    ) {
      return problem(400, 'invalid_pagination_request');
    }

    const read = (item: object, name: string) =>
      String((item as Record<string, unknown>)[name] ?? '');
    const matching = items
      .filter((item) =>
        filterRequests.every(({ propertyName, value }) =>
          read(item, propertyName).toLowerCase().includes(value.toLowerCase())
        )
      )
      .sort((a, b) => {
        for (const { propertyName, isDescending } of sortRequests) {
          const order = read(a, propertyName).localeCompare(read(b, propertyName), 'en', {
            numeric: true,
          });
          if (order !== 0) return isDescending ? -order : order;
        }
        return 0;
      });
    const totalPages = Math.ceil(matching.length / pageSize);

    return ok({
      pageNumber,
      pageSize,
      hasNextPage: pageNumber < totalPages,
      hasPreviousPage: pageNumber > 1,
      totalPages,
      data: matching.slice((pageNumber - 1) * pageSize, pageNumber * pageSize),
    });
  }

  private _push(module: string, type: string, payload: unknown): void {
    this._pushed.next(this._store(envelope(module, type, payload)));
  }

  private _periodicNotification(index: number): FakeNotification {
    const blog = this._blogs[index % this._blogs.length];

    switch (index % 3) {
      case 0:
        return this._store(
          envelope('posts', 'post-published', { blogId: blog.id, title: `News of ${blog.name}` })
        );
      case 1:
        // Shown once, never in the bell
        return { ...envelope('blogs', 'export-ready', {}), persistent: false };
      default:
        // Technical: not shown at all
        return { ...envelope('blogs', 'cache-cleared', {}), persistent: false };
    }
  }

  private _store(notification: FakeNotification): FakeNotification {
    this._notifications.push({ ...notification, isRead: false });

    return notification;
  }
}

const now = () => new Date().toISOString();

const envelope = (module: string, type: string, payload: unknown): FakeNotification => ({
  id: crypto.randomUUID(),
  module,
  type,
  payload,
  createdAt: now(),
  persistent: true,
});
