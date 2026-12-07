import { defaultIfEmpty, firstValueFrom, isObservable, Observable } from 'rxjs';

/** A value, a promise of it, or an Observable whose first value is used. */
export type MaybeAsync<T> = T | Promise<T> | Observable<T>;

/**
 * Converts a `MaybeAsync` to a promise.
 *
 * @param value - A value, a promise or an Observable
 * @returns A promise of the value; for an Observable, of its first value (`undefined` when it completes without one)
 */
export async function toPromise<T>(value: MaybeAsync<T>): Promise<T> {
  return isObservable(value) ? firstValueFrom(value.pipe(defaultIfEmpty(undefined as T))) : value;
}
