import { AppModule, AppModuleFeature } from '@mgremy/core/modules';

import type { AppRequirement } from '@sandbox/platform';

/** Descriptor of the module, in the main bundle: everything else goes through an `import()` */
export const BLOGS_MODULE: AppModule<AppRequirement> = {
  id: 'blogs',
  optional: ['posts'],
  requirement: { permissions: 'blogs:read' },
  routes: () => import('./blogs.routes').then((m) => m.default),
  nav: [
    {
      label: 'blogs.nav.title',
      icon: 'heroBookOpen',
      section: 'content',
      order: 10,
      children: [
        { label: 'blogs.nav.list', path: 'blogs', order: 10 },
        {
          label: 'blogs.nav.new',
          path: 'blogs/new',
          order: 20,
          requirement: { permissions: 'blogs:write' },
        },
      ],
    },
  ],
  translations: {
    'en-US': () => import('./i18n/en-US.json'),
    'fr-FR': () => import('./i18n/fr-FR.json'),
  },
  search: () => import('./blogs.search').then((m) => m.BlogsSearchProvider),
  notifications: () => import('./blogs.notifications').then((m) => m.BlogsNotificationHandler),
};

/** Adds the module to the application, in `provideAppModules()` */
export const withBlogsModule = (): AppModuleFeature => ({ module: BLOGS_MODULE });
