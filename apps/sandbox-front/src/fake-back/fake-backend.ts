import { FakeServer } from './fake-server';

import {
  FetchBackend,
  HttpBackend,
  HttpErrorResponse,
  HttpEvent,
  HttpRequest,
  HttpResponse,
} from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { delay, mergeMap, Observable, of } from 'rxjs';

const DELAY = 150;

/** Sends the requests of the BFF and of the API to the `FakeServer`, the others (assets) to the network */
@Injectable()
export class FakeBackend implements HttpBackend {
  private readonly _server = inject(FakeServer);
  private readonly _network = inject(FetchBackend);

  handle(request: HttpRequest<unknown>): Observable<HttpEvent<unknown>> {
    if (!/^\/(bff|api)\//.test(request.url)) return this._network.handle(request);

    return of(request).pipe(
      delay(DELAY),
      mergeMap(async () => {
        const url = request.urlWithParams;
        // As on the network: the server and the application never share an object
        const body = request.body === null ? null : JSON.parse(JSON.stringify(request.body));
        const answer = this._server.answer(request.method, url, body);
        const content = answer.body === undefined ? null : JSON.parse(JSON.stringify(answer.body));

        if (answer.status >= 400) {
          throw new HttpErrorResponse({ status: answer.status, url, error: content });
        }

        return new HttpResponse({ status: answer.status, url, body: content });
      })
    );
  }
}
