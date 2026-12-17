import { MaybeAsync } from '@mgremy/core/utils';

import { firstValueFrom, from, isObservable, Observable, of, race } from 'rxjs';

/**
 * Waits for the result of a module, until the signal is aborted: the promise is then rejected with the reason, and the
 * request of an Observable is cancelled. A module does not have to handle the signal itself.
 */
export function untilAborted<T>(result: MaybeAsync<T>, signal: AbortSignal): Promise<T> {
  const aborted = new Observable<never>((subscriber) => {
    const abort = () => subscriber.error(signal.reason);

    if (signal.aborted) return abort();

    signal.addEventListener('abort', abort);
    return () => signal.removeEventListener('abort', abort);
  });

  return firstValueFrom(race(aborted, toObservable(result)));
}

function toObservable<T>(result: MaybeAsync<T>): Observable<T> {
  if (isObservable(result)) return result;

  return result instanceof Promise ? from(result) : of(result);
}
