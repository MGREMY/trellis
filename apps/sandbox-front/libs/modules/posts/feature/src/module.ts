import { AppModule, AppModuleFeature, contribute } from '@mgremy/core/modules';

import { BLOG_DETAIL_TABS } from '@sandbox/blogs/model';
import type { AppRequirement } from '@sandbox/platform';

/** Descriptor of the module, in the main bundle: everything else goes through an `import()` */
export const POSTS_MODULE: AppModule<AppRequirement> = {
  id: 'posts',
  requires: ['blogs'],
  requirement: { permissions: 'posts:read' },
  routes: () => import('./posts.routes').then((m) => m.default),
  nav: [
    {
      label: 'posts.nav.title',
      path: 'posts',
      icon: 'heroDocumentText',
      section: 'content',
      order: 20,
    },
  ],
  slots: [
    contribute(BLOG_DETAIL_TABS, {
      label: 'posts.tab.title',
      order: 20,
      component: () => import('./blog-posts-tab').then((m) => m.BlogPostsTab),
    }),
  ],
  translations: {
    'en-US': () => import('./i18n/en-US.json'),
    'fr-FR': () => import('./i18n/fr-FR.json'),
  },
  search: () => import('./posts.search').then((m) => m.PostsSearchProvider),
  notifications: () => import('./posts.notifications').then((m) => m.PostsNotificationHandler),
};

/** Adds the module to the application, in `provideAppModules()` */
export const withPostsModule = (): AppModuleFeature => ({ module: POSTS_MODULE });
