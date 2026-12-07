import { ModuleRegistry } from './module-registry';

import { authorizedGuard } from '@mgremy/core';

import { inject } from '@angular/core';
import { CanMatchFn, Route } from '@angular/router';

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
 * its requirement sees the forbidden page; its code is not downloaded in both cases. Place it before the `**` route, and
 * under `authenticatedGuard`: no module is active for an anonymous user.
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
      inject(ModuleRegistry).declared.map(({ id, requirement, routes }) => ({
        path: id,
        // The first guard that refuses wins: an inactive module is a 404, even for a user who lacks its requirement
        canMatch: [
          moduleActiveGuard(id),
          ...(requirement === undefined ? [] : [authorizedGuard(requirement)]),
        ],
        loadChildren: routes,
      })),
  };
}
