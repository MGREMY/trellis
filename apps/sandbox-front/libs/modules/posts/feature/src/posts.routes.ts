import { Routes } from '@angular/router';
import { PostsApi } from '@sandbox/posts/data-access';

const routes: Routes = [
  {
    path: '',
    providers: [PostsApi],
    data: { breadcrumb: 'posts.nav.title' },
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./pages/post-list.page').then((m) => m.PostListPage),
      },
    ],
  },
];

export default routes;
