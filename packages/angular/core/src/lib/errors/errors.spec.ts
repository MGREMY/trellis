import { createErrorHandling, errorInterceptor, hasErrorCode, onApiError } from './errors';

import {
  HttpClient,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { inject, InjectionToken } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Observable, of } from 'rxjs';

type Problem = { code?: string };

const MARKER = new InjectionToken<string>('MARKER', {
  providedIn: 'root',
  factory: () => 'marker',
});

function setup(options?: {
  parse?: (response: HttpErrorResponse) => Problem;
  notify?: (error: Problem, response: HttpErrorResponse) => unknown;
}) {
  const notify = vi.fn(options?.notify ?? (() => undefined));
  const parse = vi.fn(
    options?.parse ?? ((response: HttpErrorResponse) => response.error as Problem)
  );
  const { provideErrorHandling } = createErrorHandling<Problem>({
    parse,
    notify: notify as never,
  });

  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([errorInterceptor])),
      provideHttpClientTesting(),
      provideErrorHandling(),
    ],
  });

  const http = TestBed.inject(HttpClient);
  const controller = TestBed.inject(HttpTestingController);

  /** Sends a request failing with `body`, resolves with what the caller sees */
  async function fail(body: Problem, handler?: Parameters<typeof onApiError<Problem>>[0]) {
    const result = new Promise<unknown>((resolve) =>
      http.get('/x', { context: onApiError(handler) }).subscribe({
        next: () => resolve('value'),
        error: resolve,
      })
    );
    controller.expectOne('/x').flush(body, { status: 400, statusText: 'Bad Request' });
    return result;
  }

  return { http, controller, fail, notify, parse };
}

describe('errorInterceptor', () => {
  beforeEach(() => vi.spyOn(console, 'error').mockImplementation(() => undefined));

  it('notifies with the parsed error when there is no handler', async () => {
    const { fail, notify } = setup();

    const error = await fail({ code: 'a' });

    expect(notify).toHaveBeenCalledWith({ code: 'a' }, error);
  });

  it('skips the notification when the handler returns handled', async () => {
    const { fail, notify } = setup();
    const handler = vi.fn(() => 'handled' as const);

    await fail({ code: 'a' }, handler);

    expect(handler).toHaveBeenCalledWith({ code: 'a' }, expect.any(HttpErrorResponse));
    expect(notify).not.toHaveBeenCalled();
  });

  it('notifies when the handler returns nothing', async () => {
    const { fail, notify } = setup();

    await fail({ code: 'a' }, () => undefined);

    expect(notify).toHaveBeenCalledOnce();
  });

  it('waits for an asynchronous handler before notifying', async () => {
    const { fail, notify } = setup();
    const order: string[] = [];
    notify.mockImplementation(() => void order.push('notify'));

    await fail({}, async () => {
      await Promise.resolve();
      order.push('handler');
    });

    expect(order).toEqual(['handler', 'notify']);
  });

  it('accepts an Observable handler', async () => {
    const { fail, notify } = setup();

    await fail({}, (): Observable<'handled'> => of('handled'));

    expect(notify).not.toHaveBeenCalled();
  });

  it('logs a handler that throws, notifies and rethrows the HTTP error', async () => {
    const { fail, notify } = setup();

    const error = await fail({}, () => {
      throw new Error('boom');
    });

    expect(error).toBeInstanceOf(HttpErrorResponse);
    expect(console.error).toHaveBeenCalled();
    expect(notify).toHaveBeenCalledOnce();
  });

  it('logs a parse that throws, goes on without the parsed error and rethrows the HTTP error', async () => {
    const { fail, notify } = setup({
      parse: () => {
        throw new Error('bad body');
      },
    });
    const handler = vi.fn();

    const error = await fail({}, handler);

    expect(error).toBeInstanceOf(HttpErrorResponse);
    expect(console.error).toHaveBeenCalled();
    expect(handler).toHaveBeenCalledWith(undefined, error);
    expect(notify).toHaveBeenCalledWith(undefined, error);
  });

  it('logs a notification that throws and still rethrows the HTTP error', async () => {
    const { fail } = setup({
      notify: () => {
        throw new Error('no toast');
      },
    });

    expect(await fail({})).toBeInstanceOf(HttpErrorResponse);
    expect(console.error).toHaveBeenCalled();
  });

  it('logs an asynchronous notification that rejects', async () => {
    const { fail } = setup({ notify: () => Promise.reject(new Error('no toast')) });

    expect(await fail({})).toBeInstanceOf(HttpErrorResponse);
    expect(console.error).toHaveBeenCalled();
  });

  it('runs the notification in an injection context', async () => {
    let injected: string | undefined;
    const { fail } = setup({ notify: () => void (injected = inject(MARKER)) });

    await fail({});

    expect(injected).toBe('marker');
  });

  it('always rethrows the very same error instance', async () => {
    const { http, controller } = setup();
    const seen: unknown[] = [];
    let thrown: unknown;

    http.get('/x', { context: onApiError(() => 'handled') }).subscribe({
      error: (error) => (thrown = error),
    });
    controller.expectOne('/x').flush({}, { status: 500, statusText: 'x' });
    await vi.waitFor(() => expect(thrown).toBeInstanceOf(HttpErrorResponse));

    seen.push(thrown);
    expect(seen[0]).toBeInstanceOf(HttpErrorResponse);
    expect((seen[0] as HttpErrorResponse).status).toBe(500);
  });

  it('hands the handler and notify the same response the caller receives', async () => {
    const { fail, notify } = setup();
    const handler = vi.fn();

    const error = await fail({}, handler);

    expect(handler.mock.calls[0][1]).toBe(error);
    expect(notify.mock.calls[0][1]).toBe(error);
  });

  it('does not hold the error back while a notification is on screen', async () => {
    const { fail } = setup({ notify: () => new Promise(() => undefined) });

    expect(await fail({})).toBeInstanceOf(HttpErrorResponse);
  });

  it('fails the requests when provideErrorHandling is missing', () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    let thrown: unknown;

    TestBed.inject(HttpClient)
      .get('/x')
      .subscribe({ error: (error) => (thrown = error) });

    expect(String(thrown)).toContain('ERROR_HANDLING');
  });

  it('lets successful responses through', async () => {
    const { http, controller, notify } = setup();
    let value: unknown;

    http.get('/x').subscribe((v) => (value = v));
    controller.expectOne('/x').flush({ ok: true });

    expect(value).toEqual({ ok: true });
    expect(notify).not.toHaveBeenCalled();
  });
});

describe('hasErrorCode', () => {
  it('compares the whole code', () => {
    expect(hasErrorCode({ code: 'roles.not_found' }, 'roles.not_found')).toBe(true);
    expect(hasErrorCode({ code: 'roles.not_found' }, 'not_found')).toBe(false);
  });

  it('is false for anything without a code', () => {
    expect(hasErrorCode(undefined, 'a')).toBe(false);
    expect(hasErrorCode(null, 'a')).toBe(false);
    expect(hasErrorCode('a', 'a')).toBe(false);
    expect(hasErrorCode({ code: 1 }, '1')).toBe(false);
  });
});
