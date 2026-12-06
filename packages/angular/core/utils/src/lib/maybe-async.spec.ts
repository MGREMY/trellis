import { toPromise } from './maybe-async';

import { EMPTY, of, throwError } from 'rxjs';

describe('toPromise', () => {
  it.each([
    ['a value', 1],
    ['a promise', Promise.resolve(1)],
    ['the first value of an Observable', of(1, 2)],
  ])('resolves %s', async (_, value) => {
    expect(await toPromise(value)).toBe(1);
  });

  it('resolves undefined when the Observable completes without a value', async () => {
    expect(await toPromise(EMPTY)).toBeUndefined();
  });

  it('rejects with the error of the Observable', async () => {
    await expect(toPromise(throwError(() => new Error('failed')))).rejects.toThrow('failed');
  });
});
