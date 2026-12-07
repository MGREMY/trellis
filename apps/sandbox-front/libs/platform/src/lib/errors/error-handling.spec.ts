import { AppToast } from '../toast/app-toast';
import { provideErrorHandling } from './error-handling';

import { errorInterceptor, onApiError } from '@mgremy/core';

import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';

async function fail(status: number, body: object, context = onApiError()) {
  const error = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([errorInterceptor])),
      provideHttpClientTesting(),
      provideErrorHandling(),
      { provide: AppToast, useValue: { error } },
    ],
  });

  const result = firstValueFrom(TestBed.inject(HttpClient).get('/api/x', { context }));
  TestBed.inject(HttpTestingController)
    .expectOne('/api/x')
    .flush(body, { status, statusText: 'Error' });
  await expect(result).rejects.toMatchObject({ status });

  return error;
}

describe('error handling', () => {
  it('shows a toast for an error that nobody handles', async () => {
    const toast = await fail(409, { code: 'concurrency_conflict' });

    expect(toast).toHaveBeenCalledExactlyOnceWith({ text: 'errors.concurrency_conflict' });
  });

  it('shows nothing for a 401, which goes to the login', async () => {
    expect(await fail(401, {})).not.toHaveBeenCalled();
  });

  it('shows nothing when the module has handled the error', async () => {
    const toast = await fail(
      404,
      {},
      onApiError(() => 'handled')
    );

    expect(toast).not.toHaveBeenCalled();
  });
});
