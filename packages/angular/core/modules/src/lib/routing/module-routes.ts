import { load } from '../loader';
import { AppModule } from '../registry/app-module';
import { ModuleRegistry } from '../registry/module-registry';

import { authorizedGuard } from '@mgremy/core/auth';

import { inject } from '@angular/core';
import { CanMatchFn, Route, Routes } from '@angular/router';

/**
 * Creates a guard matching a route only when a module is active. Otherwise the router goes on with the next routes, down
 * to the 404 page.
 *
 * @param id - Id of the module
 * @returns The guard, for `canMatch`
 *
 * @example
  { path: ':id/posts', canMatch: [moduleActiveGuard('posts')], loadComponent: () => import('./blog-posts') }
 */
export function moduleActiveGuard(id: string): CanMatchFn {
  return async () => {
    const registry = inject(ModuleRegistry);

    await registry.whenReady();

    return registry.isActive(id);
  };
}

/**
 * Creates the route holding all the modules, each one under `/<id>`. An inactive module is not matched, a user who lacks
 * its requirement sees the forbidden page; its code is not downloaded in both cases. The pages of a module receive the
 * instances of its `providers` shared with its search and notifications. Place it before the `**` route, and under
 * `authenticatedGuard`: no module is active for an anonymous user.
 *
 * @returns The route
 *
 * @example
  {
    path: '',
    canMatch: [authenticatedGuard],
    component: Layout,
    children: [moduleRoutes(), { path: '**', component: NotFound }],
  }
 */
export function moduleRoutes(): Route {
  return {
    path: '',
    loadChildren: () =>
      inject(ModuleRegistry).declared.map((module) => ({
        path: module.id,
        // The first guard that refuses wins: an inactive module is a 404, even for a user who lacks its requirement
        canMatch: [
          moduleActiveGuard(module.id),
          ...(module.requirement === undefined ? [] : [authorizedGuard(module.requirement)]),
        ],
        loadChildren: () => loadModule(module),
      })),
  };
}

/**
 * The routes of a module under a route relaying its services. The router gives a route the injector of its parent
 * route: it cannot be a child of the injector of the module, so each token asks that injector.
 */
async function loadModule(module: AppModule): Promise<Routes> {
  const scope = inject(ModuleRegistry).scopeOf(module);
  const [{ injector, tokens }, children] = await Promise.all([
    scope.services(),
    load(module.routes),
  ]);

  return [
    {
      path: '',
      providers: tokens.map((token) => ({ provide: token, useFactory: () => injector.get(token) })),
      children,
    },
  ];
}
