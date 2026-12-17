import { Loader } from '../loader';
import { NavItem } from '../navigation/nav-item';
import { NotificationHandler } from '../notifications/notification-handler';
import { SearchProvider } from '../search/search-provider';
import { SlotContribution } from '../slots/contribute';

import { Requirement } from '@mgremy/core/auth';

import { InjectionToken, Provider, Type } from '@angular/core';
import { Routes } from '@angular/router';

/**
 * Descriptor of a module. It is part of the main bundle: everything heavier than a text goes through an `import()`.
 *
 * @example
  export const POSTS_MODULE: AppModule<AppRequirement> = {
    id: 'posts',
    requires: ['blogs'],
    requirement: { permissions: 'posts:read' },
    providers: () => import('./posts.providers'),
    routes: () => import('./posts.routes'),
    nav: [{ label: 'posts.nav.title', path: 'posts', section: 'content', order: 20 }],
  };
 */
export interface AppModule<TRequirement = Requirement> {
  /** Id of the module, the same as on the back. Also its first URL segment and the prefix of its translations */
  readonly id: string;
  /** Ids of the modules it cannot work without: it is inactive when one of them is */
  readonly requires?: readonly string[];
  /** Ids of the modules it uses when they are active */
  readonly optional?: readonly string[];
  /** What a user must have to access anything of the module: routes, navigation, slots, search, notifications */
  readonly requirement?: TRequirement;
  /**
   * Loads the services shared by the pages, the search and the notifications of the module: one instance of each per
   * session, created at its first use, from the default export of the file or the list itself. Classes or `{ provide }` objects only, never `EnvironmentProviders` (the tokens
   * are relayed on the route of the module) nor `multi` providers. A service of a single page goes on its route
   */
  readonly providers?: Loader<Provider[]>;
  /** Loads the routes, mounted under `/<id>`: the default export of the file, or the list itself */
  readonly routes: Loader<Routes>;
  /** Entries added to the navigation */
  readonly nav?: readonly NavItem<TRequirement>[];
  /** What the module adds to the pages of the others, created by `contribute()` */
  readonly slots?: readonly SlotContribution<TRequirement>[];
  /** Loads the translations, by language code. The keys are prefixed by the id of the module */
  readonly translations?: Readonly<Record<string, Loader<object>>>;
  /** Loads the class searching in the module: the default export of the file, or the class itself */
  readonly search?: Loader<Type<SearchProvider<TRequirement>>>;
  /** Loads the class handling the notifications of the module: the default export of the file, or the class itself */
  readonly notifications?: Loader<Type<NotificationHandler>>;
}

/** Injection token of the modules of the build, active or not. Provided by `provideAppModules`. */
export const APP_MODULES = new InjectionToken<readonly AppModule[]>('APP_MODULES');
