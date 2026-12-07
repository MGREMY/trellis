import { PostsApi } from './posts.api';

import { errorInterceptor } from '@mgremy/core';

import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideConfig, provideErrorHandling } from '@sandbox/platform';
import { PostsErrors } from '@sandbox/posts/model';
import { firstValueFrom } from 'rxjs';

const ID = '00000001-0000-4000-8000-000000000001';
const JSON_POST = {
  id: ID,
  blogId: ID,
  title: 'Openings',
  publishedAt: '2026-11-01T09:30:00+01:00',
};
const POST = { ...JSON_POST, publishedAt: new Date('2026-11-01T08:30:00Z') };
const PAGE = {
  pageNumber: 1,
  pageSize: 20,
  hasNextPage: false,
  hasPreviousPage: false,
  totalPages: 1,
};

describe('PostsApi', () => {
  let api: PostsApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        provideErrorHandling(),
        provideConfig({ apiUrl: '/api', defaultLanguage: 'en-US', fakeBack: false }),
        PostsApi,
      ],
    });
    api = TestBed.inject(PostsApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('queries a page of posts', async () => {
    const request = { pageNumber: 1, pageSize: 20 };
    const result = firstValueFrom(api.list(request));
    const sent = http.expectOne({ method: 'QUERY', url: '/api/posts' });
    sent.flush({ ...PAGE, data: [JSON_POST] });

    expect(sent.request.body).toEqual(request);
    expect(await result).toEqual({ ...PAGE, data: [POST] });
  });

  it('gets the posts of a blog', async () => {
    const result = firstValueFrom(api.listByBlog(ID));
    http.expectOne({ method: 'GET', url: `/api/posts?blogId=${ID}` }).flush([JSON_POST]);

    expect(await result).toEqual([POST]);
  });

  it.each([
    ['list', () => api.list({ pageNumber: 1, pageSize: 20 }, onError)],
    ['listByBlog', () => api.listByBlog(ID, onError)],
  ])('gives the error of %s to the handler', async (_, call) => {
    onError.mockClear();
    const result = firstValueFrom<unknown>(call());
    http
      .expectOne((request) => request.url === '/api/posts')
      .flush({ code: PostsErrors.BlogNotFound }, { status: 404, statusText: 'Not Found' });

    await expect(result).rejects.toMatchObject({ status: 404 });
    expect(onError).toHaveBeenCalledWith(
      expect.objectContaining({ code: PostsErrors.BlogNotFound }),
      expect.objectContaining({ status: 404 })
    );
  });
});

const onError = vi.fn(() => 'handled' as const);
