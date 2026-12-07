import { untilAborted } from './until-aborted';

import { NEVER, Observable, of } from 'rxjs';

describe('untilAborted', () => {
  it.each([
    ['a value', 1],
    ['a promise', Promise.resolve(1)],
    ['an Observable', of(1)],
  ])('gives the result of %s', async (_, result) => {
    expect(await untilAborted<number>(result, new AbortController().signal)).toBe(1);
  });

  it('rejects with the reason and cancels the Observable', async () => {
    const cancelled = vi.fn();
    const controller = new AbortController();
    const result = untilAborted(new Observable(() => cancelled), controller.signal);

    controller.abort(new Error('timeout'));

    await expect(result).rejects.toThrow('timeout');
    expect(cancelled).toHaveBeenCalledOnce();
  });

  it('rejects at once when the signal is already aborted', async () => {
    await expect(untilAborted(NEVER, AbortSignal.abort(new Error('late')))).rejects.toThrow('late');
  });
});
