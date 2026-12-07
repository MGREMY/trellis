import { blogNameBreadcrumb } from './blog-name.breadcrumb';

import { moduleActiveGuard } from '@mgremy/core/modules';

import { Routes } from '@angular/router';
import { BlogsApi } from '@sandbox/blogs/data-access';
import { authorizedGuard } from '@sandbox/platform';

const routes: Routes = [
  {
    path: '',
    providers: [BlogsApi],
    data: { breadcrumb: 'blogs.nav.title' },
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./pages/blog-list.page').then((m) => m.BlogListPage),
      },
      {
        path: 'new',
        canMatch: [authorizedGuard({ permissions: 'blogs:write' })],
        data: { breadcrumb: 'blogs.nav.new' },
        loadComponent: () => import('./pages/blog-form.page').then((m) => m.BlogFormPage),
      },
      {
        path: ':blogId',
        data: { breadcrumb: blogNameBreadcrumb },
        children: [
          {
            path: '',
            pathMatch: 'full',
            loadComponent: () => import('./pages/blog-detail.page').then((m) => m.BlogDetailPage),
          },
          {
            path: 'edit',
            canMatch: [authorizedGuard({ permissions: 'blogs:write' })],
            data: { breadcrumb: 'blogs.form.edit_title' },
            loadComponent: () => import('./pages/blog-form.page').then((m) => m.BlogFormPage),
          },
          {
            path: 'posts',
            canMatch: [moduleActiveGuard('posts'), authorizedGuard({ permissions: 'posts:read' })],
            data: { breadcrumb: 'blogs.summary.title' },
            loadComponent: () => import('./pages/blog-summary.page').then((m) => m.BlogSummaryPage),
          },
        ],
      },
    ],
  },
];

export default routes;
