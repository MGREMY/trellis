import { rewriteTemplateCalls, usesMember } from './template-calls';

const rewrite = (text: string) => rewriteTemplateCalls(text, 'auth', 'authorization');

describe('rewriteTemplateCalls', () => {
  it('rewrites the calls of an interpolation and of a control flow', () => {
    const result = rewrite(`<p>{{ auth.hasRoles('admin') }}</p>@if (auth.hasRoles(['a', 'b'], 'all')) { x }`);

    expect(result.text).toBe(
      `<p>{{ authorization.isAuthorized({ roles: 'admin' }) }}</p>@if (authorization.isAuthorized({ roles: ['a', 'b'], mode: 'all' })) { x }`
    );
    expect(result.rewritten).toBe(2);
    expect(result.failed).toEqual([]);
  });

  it('adds the mode any to what is not a single role', () => {
    expect(rewrite(`{{ auth.hasRoles(['a']) }}`).text).toBe(
      `{{ authorization.isAuthorized({ roles: ['a'], mode: 'any' }) }}`
    );
    expect(rewrite(`{{ auth.hasRoles(roles) }}`).text).toBe(`{{ authorization.isAuthorized({ roles, mode: 'any' }) }}`);
    expect(rewrite(`{{ auth.hasRoles(roles, mode) }}`).text).toBe(`{{ authorization.isAuthorized({ roles, mode }) }}`);
  });

  it('writes its strings with the other quote than the attribute', () => {
    expect(rewrite(`<a [hidden]="!auth.hasRoles(roles)">x</a>`).text).toBe(
      `<a [hidden]="!authorization.isAuthorized({ roles, mode: 'any' })">x</a>`
    );
    expect(rewrite(`<a [hidden]='!auth.hasRoles(roles)'>x</a>`).text).toBe(
      `<a [hidden]='!authorization.isAuthorized({ roles, mode: "any" })'>x</a>`
    );
  });

  it('reads the arguments with commas and brackets inside', () => {
    expect(rewrite(`{{ auth.hasRoles(['a,)', "b"], cond ? 'all' : 'any') }}`).text).toBe(
      `{{ authorization.isAuthorized({ roles: ['a,)', "b"], mode: cond ? 'all' : 'any' }) }}`
    );
  });

  it('keeps this. and the safe call', () => {
    expect(rewrite(`{{ this.auth?.hasRoles('a') }}`).text).toBe(
      `{{ this.authorization.isAuthorized({ roles: 'a' }) }}`
    );
  });

  it('leaves what is not a call on the member, or has other arguments', () => {
    const result = rewrite(
      `{{ other.auth.hasRoles('a') }} {{ auth.hasRoles() }} {{ auth.hasRoles(a, b, c) }} {{ myauth.hasRoles('a') }}`
    );

    expect(result.rewritten).toBe(0);
    expect(result.failed).toHaveLength(2);
    expect(result.text).toContain("other.auth.hasRoles('a')");
  });

  it('tells where it uses the member', () => {
    expect(usesMember('{{ auth.user() }}', 'auth')).toBe(true);
    expect(usesMember('<div class="auth-form"></div> {{ x.auth }}', 'auth')).toBe(false);
  });
});
