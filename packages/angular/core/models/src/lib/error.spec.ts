import { ZProblemDetails } from './error';

describe('ZProblemDetails', () => {
  it('keeps the extension members', () => {
    const problem = { title: 'Conflict', status: 409, code: 'roles.name_taken' };

    expect(ZProblemDetails.parse(problem)).toEqual(problem);
  });

  it('rejects what is not a problem', () => {
    expect(ZProblemDetails.safeParse('<html></html>').success).toBe(false);
  });
});
