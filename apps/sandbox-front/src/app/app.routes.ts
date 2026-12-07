import { HomePage } from './home.page';

import { moduleRoutes } from '@mgremy/core/modules';

import { Routes } from '@angular/router';
import { authenticatedGuard } from '@sandbox/platform';
import { ForbiddenPage, NotFoundPage, ShellLayout } from '@sandbox/shell';

export const appRoutes: Routes = [
  {
    path: '',
    canMatch: [authenticatedGuard],
    component: ShellLayout,
    data: { breadcrumb: 'shell.home' },
    children: [
      { path: '', pathMatch: 'full', component: HomePage },
      { path: 'forbidden', component: ForbiddenPage },
      moduleRoutes(),
      { path: '**', component: NotFoundPage },
    ],
  },
];
