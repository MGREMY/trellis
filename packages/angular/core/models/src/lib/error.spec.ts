import { ProblemDetailsSchema } from './error';

describe('ProblemDetailsSchema', () => {
  it('keeps the extension members', () => {
    const problem = { title: 'Conflict', status: 409, code: 'roles.name_taken' };

    expect(ProblemDetailsSchema.parse(problem)).toEqual(problem);
  });

  it('rejects what is not a problem', () => {
    expect(ProblemDetailsSchema.safeParse('<html></html>').success).toBe(false);
  });
});
