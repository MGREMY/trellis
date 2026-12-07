import { rewriteRouteGuards } from './route-guards';
import { formatText, rewriteFile } from './workspace.testing';

const run = (source: string) => rewriteFile(source, (file, warnings) => rewriteRouteGuards(file, warnings));
const same = (text: string) => formatText(text, 'a.ts');

describe('rewriteRouteGuards', () => {
  it('replaces authGuard by authenticatedGuard, in canMatch', async () => {
    const { text, warnings } = await run(`
import { Routes } from '@angular/router';
import { authGuard } from '@mgremy/core/guards';

export const routes: Routes = [
  { path: 'account', canActivate: [authGuard], loadChildren: () => import('./account') },
];
`);

    expect(text).toBe(
      await same(`
import { Routes } from '@angular/router';
import { authenticatedGuard } from '@mgremy/core';

export const routes: Routes = [
  { path: 'account', canMatch: [authenticatedGuard], loadChildren: () => import('./account') },
];
`)
    );
    expect(warnings).toEqual([]);
  });

  describe('notAuthGuard', () => {
    it.each([
      ['an array', `['/', 'dashboard']`],
      ['a string', `'/dashboard'`],
    ])('moves returnPath (%s) to redirectTo', async (_, returnPath) => {
      const { text, warnings } = await run(`
import { notAuthGuard } from '@mgremy/core/guards';

export const routes = [
  {
    path: 'login',
    canActivate: [notAuthGuard],
    data: { notAuthGuard: { returnPath: ${returnPath} } },
    component: Login,
  },
];
`);

      expect(text).toBe(
        await same(`
import { anonymousGuard } from '@mgremy/core';

export const routes = [
  {
    path: 'login',
    canMatch: [anonymousGuard({ redirectTo: ${returnPath} })],
    component: Login,
  },
];
`)
      );
      expect(warnings).toEqual([]);
    });

    it('calls anonymousGuard without option when there is no returnPath, and keeps the other data', async () => {
      const { text } = await run(`
import { notAuthGuard } from '@mgremy/core/guards';

export const routes = [
  { path: 'a', canActivate: [notAuthGuard], data: { title: 'A' } },
  { path: 'b', canActivate: [notAuthGuard], data: { notAuthGuard: {} } },
  { path: 'c', canActivate: [notAuthGuard] },
];
`);

      expect(text).toBe(
        await same(`
import { anonymousGuard } from '@mgremy/core';

export const routes = [
  { path: 'a', canMatch: [anonymousGuard()], data: { title: 'A' } },
  { path: 'b', canMatch: [anonymousGuard()] },
  { path: 'c', canMatch: [anonymousGuard()] },
];
`)
      );
    });
  });

  describe('hasRoleGuard', () => {
    it('writes the options as arguments, with the explicit defaults of 0.25', async () => {
      const { text, warnings } = await run(`
import { hasRoleGuard, HasRoleGuardData } from '@mgremy/core/guards';

export const routes = [
  {
    path: 'admin',
    canActivate: [hasRoleGuard],
    data: { hasRoleGuard: { roles: [roles.Admin] } satisfies HasRoleGuardData },
  },
  {
    path: 'users',
    canActivate: [hasRoleGuard],
    data: {
      hasRoleGuard: { mode: 'all', roles: ['a', 'b'], redirectTo: ['/', 'dashboard'] },
      title: 'Users',
    },
  },
  {
    path: 'billing',
    canActivate: [hasRoleGuard],
    data: { hasRoleGuard: { roles: ['billing'], redirectTo: '/home' } },
  },
];
`);

      expect(text).toBe(
        await same(`
import { authorizedGuard } from '@mgremy/core';

export const routes = [
  {
    path: 'admin',
    canMatch: [authorizedGuard({ roles: [roles.Admin], mode: 'any' }, { redirectTo: ['/'] })],
  },
  {
    path: 'users',
    canMatch: [
      authorizedGuard({ roles: ['a', 'b'], mode: 'all' }, { redirectTo: ['/', 'dashboard'] }),
    ],
    data: {
      title: 'Users',
    },
  },
  {
    path: 'billing',
    canMatch: [authorizedGuard({ roles: ['billing'], mode: 'any' }, { redirectTo: '/home' })],
  },
];
`)
      );
      expect(warnings).toEqual([]);
    });

    it('supports the shorthand properties', async () => {
      const { text } = await run(`
import { hasRoleGuard } from '@mgremy/core/guards';

const roles = ['admin'];

export const routes = [
  { path: 'a', canActivate: [hasRoleGuard], data: { hasRoleGuard: { roles } } },
];
`);

      expect(text).toContain("canMatch: [authorizedGuard({ roles: roles, mode: 'any' }, { redirectTo: ['/'] })]");
    });
  });

  describe('guards around', () => {
    it('keeps the other guards in canActivate and the existing canMatch ones', async () => {
      const { text } = await run(`
import { authGuard, hasRoleGuard } from '@mgremy/core/guards';

export const routes = [
  {
    path: 'a',
    canActivate: [authGuard, unsavedChangesGuard, hasRoleGuard],
    canMatch: [featureFlag],
    data: { hasRoleGuard: { roles: ['x'], mode: 'any' } },
  },
];
`);

      expect(text).toBe(
        await same(`
import { authenticatedGuard, authorizedGuard } from '@mgremy/core';

export const routes = [
  {
    path: 'a',
    canActivate: [unsavedChangesGuard],
    canMatch: [
      featureFlag,
      authenticatedGuard,
      authorizedGuard({ roles: ['x'], mode: 'any' }, { redirectTo: ['/'] }),
    ],
  },
];
`)
      );
    });

    it('respects the aliases and merges into the import of @mgremy/core', async () => {
      const { text } = await run(`
import { provideStorageConfig } from '@mgremy/core';
import { authGuard as signedIn, notAuthGuard } from '@mgremy/core/guards';

export const routes = [
  { path: 'a', canActivate: [signedIn] },
  { path: 'b', canActivate: [notAuthGuard] },
];
`);

      expect(text).toBe(
        await same(`
import { provideStorageConfig, authenticatedGuard, anonymousGuard } from '@mgremy/core';

export const routes = [
  { path: 'a', canMatch: [authenticatedGuard] },
  { path: 'b', canMatch: [anonymousGuard()] },
];
`)
      );
    });

    it('rewrites the nested routes, and reuses an authenticatedGuard already imported', async () => {
      const { text } = await run(`
import { authenticatedGuard } from '@mgremy/core';
import { authGuard } from '@mgremy/core/guards';

export const routes = [
  { path: 'a', canActivate: [authGuard], children: [{ path: 'b', canActivate: [authGuard] }] },
];
`);

      expect(text).toBe(
        await same(`
import { authenticatedGuard } from '@mgremy/core';

export const routes = [
  {
    path: 'a',
    canMatch: [authenticatedGuard],
    children: [{ path: 'b', canMatch: [authenticatedGuard] }],
  },
];
`)
      );
    });
  });

  describe('what it leaves untouched', () => {
    it('leaves a hasRoleGuard whose data is not literal, with its warning', async () => {
      const { text, warnings } = await run(`
import { authGuard, hasRoleGuard } from '@mgremy/core/guards';

export const routes = [
  { path: 'a', canActivate: [authGuard, hasRoleGuard], data: adminData },
  { path: 'b', canActivate: [hasRoleGuard], data: { hasRoleGuard: { roles: ['a'], mode } } },
  { path: 'c', canActivate: [hasRoleGuard], data: { hasRoleGuard: { roles: ['a'], tag: 1 } } },
  { path: 'd', canActivate: [hasRoleGuard] },
];
`);

      expect(text).toBe(
        await same(`
import { hasRoleGuard } from '@mgremy/core/guards';
import { authenticatedGuard } from '@mgremy/core';

export const routes = [
  { path: 'a', canMatch: [authenticatedGuard], canActivate: [hasRoleGuard], data: adminData },
  { path: 'b', canActivate: [hasRoleGuard], data: { hasRoleGuard: { roles: ['a'], mode } } },
  { path: 'c', canActivate: [hasRoleGuard], data: { hasRoleGuard: { roles: ['a'], tag: 1 } } },
  { path: 'd', canActivate: [hasRoleGuard] },
];
`)
      );
      expect(warnings).toEqual([
        expect.stringContaining('feature.ts:5 hasRoleGuard: the data of the route is not an object literal'),
        expect.stringContaining("feature.ts:8 hasRoleGuard: data.hasRoleGuard.mode is not 'any' or 'all'"),
        expect.stringContaining('feature.ts:9 hasRoleGuard: its data has the unexpected key tag'),
        expect.stringContaining('feature.ts:10 hasRoleGuard: data.hasRoleGuard is missing'),
      ]);
    });

    it('leaves the guards of a route whose canMatch is not an array literal', async () => {
      const { text, warnings } = await run(`
import { authGuard } from '@mgremy/core/guards';

export const routes = [{ path: 'a', canActivate: [authGuard], canMatch: matchers }];
`);

      expect(text).toContain('canActivate: [authGuard], canMatch: matchers');
      expect(warnings).toEqual([expect.stringContaining('canMatch of the route is not an array literal')]);
    });

    it('keeps the import of a guard used elsewhere', async () => {
      const { text } = await run(`
import { authGuard } from '@mgremy/core/guards';

export const routes = [{ path: 'a', canActivate: [authGuard] }];
export const guards = [authGuard];
`);

      expect(text).toContain("import { authGuard } from '@mgremy/core/guards';");
      expect(text).toContain('canMatch: [authenticatedGuard]');
    });

    it('does not rewrite a name already declared in the file', async () => {
      const { text, warnings } = await run(`
import { authGuard } from '@mgremy/core/guards';

const authenticatedGuard = () => true;

export const routes = [{ path: 'a', canActivate: [authGuard] }];
`);

      expect(text).toContain('canActivate: [authGuard]');
      expect(warnings).toEqual([expect.stringContaining('authenticatedGuard is already used')]);
    });
  });

  it('changes nothing when run twice', async () => {
    const { text, tree } = await run(`
import { authGuard } from '@mgremy/core/guards';

export const routes = [{ path: 'a', canActivate: [authGuard] }];
`);

    const second = await rewriteFile(tree.read('apps/shop/src/app/feature.ts', 'utf-8') ?? '', (file, warnings) =>
      rewriteRouteGuards(file, warnings)
    );

    expect(second.text).toBe(text);
  });
});
