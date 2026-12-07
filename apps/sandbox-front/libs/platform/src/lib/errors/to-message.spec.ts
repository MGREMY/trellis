import { toMessage } from './to-message';

describe('toMessage', () => {
  it('translates a code of the platform, with its parameters', () => {
    expect(toMessage({ code: 'not_empty', params: { count: 2 } }, 409)).toEqual({
      text: 'errors.not_empty',
      params: { count: 2 },
    });
  });

  it.each([
    [403, 'errors.forbidden'],
    [404, 'errors.not_found'],
    [409, 'errors.conflict'],
    [500, 'errors.server'],
    [502, 'errors.server'],
    [418, 'errors.unknown'],
  ])('uses the status %i for the code of a module', (status, text) => {
    expect(toMessage({ code: 'blogs.not_found' }, status)).toEqual({ text });
  });

  it('tells that the server cannot be reached', () => {
    expect(toMessage({ kind: 'offline' }, 0)).toEqual({ text: 'errors.offline' });
  });

  it('accepts an error without any body', () => {
    expect(toMessage(undefined, 400)).toEqual({ text: 'errors.unknown' });
  });
});
