import { createAuth } from '../authentication/create-auth';
import { bffClient, BffClientOptions } from './bff-client';
import { bffInterceptor } from './bff-interceptor';

import { Location } from '@angular/common';
import {
  HttpClient,
  HttpContext,
  HttpContextToken,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationInitStatus, DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';

const jane = { sub: '1', name: 'Jane', email: null, logoutUrl: '/bff/logout' };

const unauthorized = { status: 401, statusText: 'Unauthorized' };
const forbidden = { status: 403, statusText: 'Forbidden' };
const serverError = { status: 500, statusText: 'Server error' };
const csrfProblem = { code: 'csrf_token_invalid' };

const loginUrl = `/bff/login?returnUrl=${encodeURIComponent('/users?page=2')}`;

async function setup(options?: BffClientOptions) {
  const document = { location: { href: '' }, cookie: 'XSRF-TOKEN=old' };
  const auth = createAuth({ client: bffClient(options) });

  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([bffInterceptor])),
      provideHttpClientTesting(),
      auth.provideAuth(),
      { provide: DOCUMENT, useValue: document },
    ],
  });

  const http = TestBed.inject(HttpTestingController);
  http.expectOne(options?.userUrl ?? '/bff/user').flush(jane);
  await TestBed.inject(ApplicationInitStatus).donePromise;
  TestBed.inject(Location).go('/users', 'page=2');

  return {
    document,
    http,
    service: TestBed.runInInjectionContext(() => auth.injectAuth()),
    client: TestBed.inject(HttpClient),
  };
}

/** Sends a POST refused for its CSRF token */
async function sendRefused(context = new HttpContext()) {
  const test = await setup();
  const response = firstValueFrom(test.client.post('/api/users', { name: 'Joe' }, { context }));
  // The tests await it later
  response.catch(() => undefined);

  const first = test.http.expectOne('/api/users');
  expect(first.request.headers.get('X-XSRF-TOKEN')).toBe('old');
  first.flush(csrfProblem, forbidden);

  return { ...test, response };
}

/** Answers the reload of the user, which renews the CSRF cookie */
async function renewToken({ document, http }: Awaited<ReturnType<typeof setup>>, token = 'new') {
  document.cookie = `XSRF-TOKEN=${token}`;
  http.expectOne('/bff/user').flush(jane);
  await nextTask();
}

const nextTask = () => new Promise((resolve) => setTimeout(resolve));

describe('bffInterceptor', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('goes to the login on a 401, forgets the user and rethrows the error', async () => {
    const { client, document, http, service } = await setup();

    const response = firstValueFrom(client.get('/api/users'));
    http.expectOne('/api/users').flush(null, unauthorized);

    await expect(response).rejects.toMatchObject({ status: 401, url: '/api/users' });
    expect(service.isAuthenticated()).toBe(false);
    expect(document.location.href).toBe(loginUrl);
  });

  it('leaves the 401 of another origin to the caller', async () => {
    const { client, document, http, service } = await setup();

    const response = firstValueFrom(client.get('https://maps.example.com/tiles'));
    http.expectOne('https://maps.example.com/tiles').flush(null, unauthorized);

    await expect(response).rejects.toMatchObject({ status: 401 });
    expect(service.isAuthenticated()).toBe(true);
    expect(document.location.href).toBe('');
  });

  it.each([undefined, { userUrl: '/auth/me' }])(
    'does not go to the login on the 401 of the user request (%o)',
    async (options) => {
      const { document, http, service } = await setup(options);

      const reloaded = service.init();
      http.expectOne(options?.userUrl ?? '/bff/user').flush(null, unauthorized);
      await reloaded;

      expect(service.isAuthenticated()).toBe(false);
      expect(document.location.href).toBe('');
    }
  );

  it.each([
    { body: { code: 'users.locked' }, ...forbidden },
    { body: null, ...forbidden },
    { body: csrfProblem, status: 400, statusText: 'Bad request' },
    { body: null, ...serverError },
  ])('leaves the other errors alone ($status, $body)', async ({ body, ...status }) => {
    const { client, document, http, service } = await setup();

    const response = firstValueFrom(client.post('/api/users', {}));
    http.expectOne('/api/users').flush(body, status);

    await expect(response).rejects.toMatchObject({ status: status.status });
    expect(service.isAuthenticated()).toBe(true);
    expect(document.location.href).toBe('');
  });

  it('sends a request refused for its CSRF token again, with the new token', async () => {
    const test = await sendRefused();
    await renewToken(test);

    const retry = test.http.expectOne('/api/users');
    expect(retry.request.headers.get('X-XSRF-TOKEN')).toBe('new');
    expect(retry.request.method).toBe('POST');
    expect(retry.request.body).toEqual({ name: 'Joe' });
    retry.flush({ id: 1 });

    expect(await test.response).toEqual({ id: 1 });
  });

  it('retries once only, then gives the error of the retry', async () => {
    const test = await sendRefused();
    await renewToken(test);

    const second = { ...csrfProblem, traceId: 'second' };
    test.http.expectOne('/api/users').flush(second, forbidden);

    await expect(test.response).rejects.toMatchObject({ status: 403, error: second });
    await nextTask();
    expect(test.document.location.href).toBe('');
  });

  it('gives the error of a retry that fails for another reason', async () => {
    const test = await sendRefused();
    await renewToken(test);

    test.http.expectOne('/api/users').flush(null, serverError);

    await expect(test.response).rejects.toMatchObject({ status: 500 });
  });

  it('goes to the login when the retry gets a 401', async () => {
    const test = await sendRefused();
    await renewToken(test);

    test.http.expectOne('/api/users').flush(null, unauthorized);

    await expect(test.response).rejects.toMatchObject({ status: 401 });
    expect(test.service.isAuthenticated()).toBe(false);
    expect(test.document.location.href).toBe(loginUrl);
  });

  it('gives the original error when the token cannot be renewed', async () => {
    const { document, http, response, service } = await sendRefused();

    http.expectOne('/bff/user').flush(null, serverError);

    await expect(response).rejects.toBeInstanceOf(HttpErrorResponse);
    await expect(response).rejects.toMatchObject({ status: 403, error: csrfProblem });
    expect(service.isAuthenticated()).toBe(true);
    expect(document.location.href).toBe('');
  });

  it('goes to the login and gives the original error when the session is over', async () => {
    const { document, http, response } = await sendRefused();

    http.expectOne('/bff/user').flush(null, unauthorized);

    await expect(response).rejects.toMatchObject({ status: 403, error: csrfProblem });
    expect(document.location.href).toBe(loginUrl);
  });

  it('keeps the context of the request, and retries the next one sharing it', async () => {
    const TOKEN = new HttpContextToken(() => 'default');
    const context = new HttpContext().set(TOKEN, 'mine');
    const test = await sendRefused(context);
    await renewToken(test);
    const retry = test.http.expectOne('/api/users');
    expect(retry.request.context.get(TOKEN)).toBe('mine');
    retry.flush({ id: 1 });
    await test.response;

    const next = firstValueFrom(test.client.post('/api/users', {}, { context }));
    test.http.expectOne('/api/users').flush(csrfProblem, forbidden);
    await renewToken(test, 'newer');
    const nextRetry = test.http.expectOne('/api/users');
    expect(nextRetry.request.headers.get('X-XSRF-TOKEN')).toBe('newer');
    nextRetry.flush({ id: 2 });

    expect(await next).toEqual({ id: 2 });
  });
});
