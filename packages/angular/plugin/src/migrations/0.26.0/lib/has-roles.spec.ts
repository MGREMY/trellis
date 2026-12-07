import { rewriteHasRoles } from './has-roles';
import { formatText, rewriteFile } from './workspace.testing';

const run = (source: string, files: Record<string, string> = {}) =>
  rewriteFile(source, (file, warnings, tree) => rewriteHasRoles(file, warnings, tree), files);
const same = (text: string) => formatText(text, 'a.ts');

describe('rewriteHasRoles', () => {
  describe('a field', () => {
    it('injects the authorization service next to it, and drops the field nothing uses any more', async () => {
      const { text, warnings } = await run(`
import { AUTH_SERVICE } from '@mgremy/core';
import { Component, inject } from '@angular/core';

@Component({ selector: 'app-nav', template: '' })
export class Nav {
  private readonly _auth = inject(AUTH_SERVICE);

  canEdit() {
    return this._auth.hasRoles('editor') && this._auth.hasRoles(['a', 'b'], 'all') && this._auth.hasRoles(roles);
  }
}
`);

      expect(text).toBe(
        await same(`
import { AUTHORIZATION_SERVICE } from '@mgremy/core';
import { Component, inject } from '@angular/core';

@Component({ selector: 'app-nav', template: '' })
export class Nav {
  private readonly _authorization = inject(AUTHORIZATION_SERVICE);

  canEdit() {
    return (
      this._authorization.isAuthorized({ roles: 'editor' }) &&
      this._authorization.isAuthorized({ roles: ['a', 'b'], mode: 'all' }) &&
      this._authorization.isAuthorized({ roles, mode: 'any' })
    );
  }
}
`)
      );
      expect(warnings).toEqual([]);
    });

    it('keeps the field when something else uses it, and writes the same modifiers', async () => {
      const { text } = await run(`
import { AUTH_SERVICE, IAuthService } from '@mgremy/core';
import { Component, inject } from '@angular/core';

@Component({ selector: 'app-nav', template: '' })
export class Nav {
  // The user
  protected readonly auth: IAuthService = inject(AUTH_SERVICE);

  user = this.auth.user;
  ok = this.auth.hasRoles(['a']);
}
`);

      expect(text).toBe(
        await same(`
import { AUTH_SERVICE, IAuthService, AUTHORIZATION_SERVICE } from '@mgremy/core';
import { Component, inject } from '@angular/core';

@Component({ selector: 'app-nav', template: '' })
export class Nav {
  // The user
  protected readonly auth: IAuthService = inject(AUTH_SERVICE);
  protected readonly authorization = inject(AUTHORIZATION_SERVICE);

  user = this.auth.user;
  ok = this.authorization.isAuthorized({ roles: ['a'], mode: 'any' });
}
`)
      );
    });

    it('rewrites the inline template and the templateUrl file', async () => {
      const { text, tree } = await run(
        `
import { AUTH_SERVICE } from '@mgremy/core';
import { Component, inject } from '@angular/core';

@Component({ selector: 'app-nav', templateUrl: './feature.html' })
export class Nav {
  protected readonly auth = inject(AUTH_SERVICE);
}

@Component({ selector: 'app-other', template: '<a [hidden]="!auth.hasRoles([\\'x\\'])">x</a>' })
export class Other {
  protected readonly auth = inject(AUTH_SERVICE);
}
`,
        { 'apps/shop/src/app/feature.html': `@if (auth.hasRoles('admin')) { <p>{{ auth.user()?.name }}</p> }` }
      );

      expect(tree.read('apps/shop/src/app/feature.html', 'utf-8')).toBe(
        `@if (authorization.isAuthorized({ roles: 'admin' })) { <p>{{ auth.user()?.name }}</p> }`
      );
      expect(text).toContain('protected readonly auth = inject(AUTH_SERVICE);');
      expect(text).toContain('protected readonly authorization = inject(AUTHORIZATION_SERVICE);');
      expect(text).toContain("!authorization.isAuthorized({ roles: ['x'], mode: 'any' })");
    });

    it('drops the field when only the template used it, and it was protected', async () => {
      const { text } = await run(
        `
import { AUTH_SERVICE } from '@mgremy/core';
import { Component, inject } from '@angular/core';

@Component({ selector: 'app-nav', templateUrl: './feature.html' })
export class Nav {
  protected readonly auth = inject(AUTH_SERVICE);
}
`,
        { 'apps/shop/src/app/feature.html': `@if (auth.hasRoles('admin')) { <p>x</p> }` }
      );

      expect(text).toBe(
        await same(`
import { AUTHORIZATION_SERVICE } from '@mgremy/core';
import { Component, inject } from '@angular/core';

@Component({ selector: 'app-nav', templateUrl: './feature.html' })
export class Nav {
  protected readonly authorization = inject(AUTHORIZATION_SERVICE);
}
`)
      );
    });

    it('keeps a public field, which other files may read', async () => {
      const { text } = await run(`
import { AUTH_SERVICE } from '@mgremy/core';
import { inject } from '@angular/core';

export class Guard {
  readonly auth = inject(AUTH_SERVICE);
  ok = this.auth.hasRoles('a');
}
`);

      expect(text).toContain('readonly auth = inject(AUTH_SERVICE);');
      expect(text).toContain('readonly authorization = inject(AUTHORIZATION_SERVICE);');
    });

    it('reuses an authorization service already injected', async () => {
      const { text } = await run(`
import { AUTH_SERVICE, AUTHORIZATION_SERVICE } from '@mgremy/core';
import { inject } from '@angular/core';

export class Guard {
  private readonly _auth = inject(AUTH_SERVICE);
  private readonly _authz = inject(AUTHORIZATION_SERVICE);
  ok = this._auth.hasRoles('a');
}
`);

      expect(text).toContain("ok = this._authz.isAuthorized({ roles: 'a' });");
      expect(text).not.toContain('_authorization');
    });

    it('respects the aliases of the imports', async () => {
      const { text } = await run(`
import { AUTH_SERVICE as AUTH } from '@mgremy/core';
import { inject as get } from '@angular/core';

export class Guard {
  readonly auth = get(AUTH);
  ok = this.auth.hasRoles('a');
}
`);

      expect(text).toContain('readonly authorization = get(AUTHORIZATION_SERVICE);');
    });
  });

  describe('a variable and an inline inject', () => {
    it('injects next to the variable and drops it when unused', async () => {
      const { text } = await run(`
import { AUTH_SERVICE } from '@mgremy/core';
import { inject } from '@angular/core';

export const guard = () => {
  const auth = inject(AUTH_SERVICE);
  return auth.hasRoles(['a'], 'any');
};

export const other = () => {
  const auth = inject(AUTH_SERVICE);
  return auth.isAuthenticated() && auth.hasRoles('b');
};
`);

      expect(text).toBe(
        await same(`
import { AUTH_SERVICE, AUTHORIZATION_SERVICE } from '@mgremy/core';
import { inject } from '@angular/core';

export const guard = () => {
  const authorization = inject(AUTHORIZATION_SERVICE);
  return authorization.isAuthorized({ roles: ['a'], mode: 'any' });
};

export const other = () => {
  const auth = inject(AUTH_SERVICE);
  const authorization = inject(AUTHORIZATION_SERVICE);
  return auth.isAuthenticated() && authorization.isAuthorized({ roles: 'b' });
};
`)
      );
    });

    it('rewrites an inline inject', async () => {
      const { text } = await run(`
import { AUTH_SERVICE } from '@mgremy/core';
import { inject } from '@angular/core';

export const ok = () => inject(AUTH_SERVICE).hasRoles('a');
`);

      expect(text).toBe(
        await same(`
import { AUTHORIZATION_SERVICE } from '@mgremy/core';
import { inject } from '@angular/core';

export const ok = () => inject(AUTHORIZATION_SERVICE).isAuthorized({ roles: 'a' });
`)
      );
    });
  });

  describe('what it leaves untouched', () => {
    it('warns for a receiver it cannot follow, and for arguments it does not know', async () => {
      const { text, warnings } = await run(`
import { AUTH_SERVICE } from '@mgremy/core';
import { inject } from '@angular/core';

export class A {
  constructor(private readonly service: SomeService) {}
  private readonly _auth = inject(AUTH_SERVICE);

  a() { return this.service.hasRoles('a'); }
  b() { return this._auth.hasRoles(); }
  c() { return getAuth().hasRoles('a'); }
}
`);

      expect(text).toContain("this.service.hasRoles('a')");
      expect(text).toContain('this._auth.hasRoles()');
      expect(text).toContain("getAuth().hasRoles('a')");
      expect(warnings).toHaveLength(3);
      expect(warnings).toEqual(
        expect.arrayContaining([
          expect.stringContaining('feature.ts:9 hasRoles: cannot tell which service'),
          expect.stringContaining('feature.ts:10 hasRoles: unexpected arguments'),
          expect.stringContaining('feature.ts:11 hasRoles: cannot tell which service'),
        ])
      );
    });

    it('does nothing for a file that does not import AUTH_SERVICE, but warns', async () => {
      const { warnings } = await run(`
import { x } from '@mgremy/core';

export const ok = (user: any) => user.hasRoles('a');
`);

      expect(warnings).toHaveLength(1);
    });

    it('warns for a template call it cannot read', async () => {
      const { warnings, text } = await run(
        `
import { AUTH_SERVICE } from '@mgremy/core';
import { Component, inject } from '@angular/core';

@Component({ selector: 'app-nav', templateUrl: './feature.html' })
export class Nav {
  protected readonly auth = inject(AUTH_SERVICE);
}
`,
        { 'apps/shop/src/app/feature.html': `<p>\n{{ auth.hasRoles() }}</p>` }
      );

      expect(warnings).toEqual([
        expect.stringContaining('apps/shop/src/app/feature.html:2 hasRoles: unexpected arguments in the template'),
      ]);
      expect(text).toContain('protected readonly auth = inject(AUTH_SERVICE);');
    });
  });

  it('changes nothing when run twice', async () => {
    const { text, tree } = await run(`
import { AUTH_SERVICE } from '@mgremy/core';
import { inject } from '@angular/core';

export class Guard {
  private readonly _auth = inject(AUTH_SERVICE);
  ok = this._auth.hasRoles('a');
}
`);
    const second = await run(tree.read('apps/shop/src/app/feature.ts', 'utf-8') ?? '');

    expect(second.text).toBe(text);
    expect(second.warnings).toEqual([]);
  });
});
