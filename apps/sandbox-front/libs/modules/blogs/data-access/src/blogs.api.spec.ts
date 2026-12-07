import { BlogsApi } from './blogs.api';

import { errorInterceptor } from '@mgremy/core';

import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Blog, BlogsErrors } from '@sandbox/blogs/model';
import { provideConfig, provideErrorHandling } from '@sandbox/platform';
import { firstValueFrom, Observable } from 'rxjs';

const ID = '00000001-0000-4000-8000-000000000001';
const INPUT = { name: 'Chess', description: null };
const JSON_BLOG = { id: ID, ...INPUT, createdAt: '2026-11-01T09:30:00+01:00' };
const BLOG: Blog = { ...JSON_BLOG, createdAt: new Date('2026-11-01T08:30:00Z') };
const PAGE = {
  pageNumber: 1,
  pageSize: 20,
  hasNextPage: false,
  hasPreviousPage: false,
  totalPages: 1,
};
const POST = { id: ID, blogId: ID, title: 'Openings', publishedAt: null };

type OnError = Parameters<BlogsApi['getById']>[1];

const request = { pageNumber: 1, pageSize: 20 };
const calls: {
  name: string;
  call: (api: BlogsApi, onError?: OnError) => Observable<unknown>;
  method: string;
  url: string;
  body: unknown;
  response: object;
  parsed: unknown;
}[] = [
  {
    name: 'list',
    call: (api, onError) => api.list(request, onError),
    method: 'QUERY',
    url: '/api/blogs',
    body: request,
    response: { ...PAGE, data: [JSON_BLOG] },
    parsed: { ...PAGE, data: [BLOG] },
  },
  {
    name: 'getById',
    call: (api, onError) => api.getById(ID, onError),
    method: 'GET',
    url: `/api/blogs/${ID}`,
    body: null,
    response: JSON_BLOG,
    parsed: BLOG,
  },
  {
    name: 'getPosts',
    call: (api, onError) => api.getPosts(ID, onError),
    method: 'GET',
    url: `/api/blogs/${ID}/posts`,
    body: null,
    response: [POST],
    parsed: [POST],
  },
  {
    name: 'create',
    call: (api, onError) => api.create(INPUT, onError),
    method: 'POST',
    url: '/api/blogs',
    body: INPUT,
    response: JSON_BLOG,
    parsed: BLOG,
  },
  {
    name: 'update',
    call: (api, onError) => api.update(ID, INPUT, onError),
    method: 'PUT',
    url: `/api/blogs/${ID}`,
    body: INPUT,
    response: JSON_BLOG,
    parsed: BLOG,
  },
];

describe('BlogsApi', () => {
  let api: BlogsApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        provideErrorHandling(),
        provideConfig({ apiUrl: '/api', defaultLanguage: 'en-US', fakeBack: false }),
        BlogsApi,
      ],
    });
    api = TestBed.inject(BlogsApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  describe.each(calls)('$name', ({ call, method, url, body, response, parsed }) => {
    it('sends the request and parses the response', async () => {
      const result = firstValueFrom(call(api));
      const sent = http.expectOne({ method, url });
      sent.flush(response);

      expect(sent.request.body).toEqual(body);
      expect(await result).toEqual(parsed);
    });

    it('gives the error to the handler', async () => {
      const onError = vi.fn(() => 'handled' as const);
      const result = firstValueFrom(call(api, onError));
      http
        .expectOne({ method, url })
        .flush({ code: BlogsErrors.NotFound }, { status: 404, statusText: 'Not Found' });

      await expect(result).rejects.toMatchObject({ status: 404 });
      expect(onError).toHaveBeenCalledWith(
        expect.objectContaining({ code: BlogsErrors.NotFound }),
        expect.objectContaining({ status: 404 })
      );
    });
  });

  it('refuses a response that does not match the contract', async () => {
    const result = firstValueFrom(api.getById(ID));
    http.expectOne(`/api/blogs/${ID}`).flush({ ...JSON_BLOG, createdAt: 'yesterday' });

    await expect(result).rejects.toThrow();
  });
});
