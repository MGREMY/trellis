import { SlotContribution } from './contribute';
import { NavItem } from './nav-item';
import { NotificationHandler } from './notification-handler';
import { SearchProvider } from './search-provider';

import { Requirement } from '@mgremy/core';

import { InjectionToken, Type } from '@angular/core';
import { Routes } from '@angular/router';

/**
 * Descriptor of a module. It is part of the main bundle: everything heavier than a text goes through an `import()`.
 *
 * @example
  export const POSTS_MODULE: AppModule<AppRequirement> = {
    id: 'posts',
    requires: ['blogs'],
    requirement: { permissions: 'posts:read' },
    routes: () => import('./posts.routes').then((m) => m.default),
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
  /** Loads the routes, mounted under `/<id>` */
  readonly routes: () => Promise<Routes>;
  /** Entries added to the navigation */
  readonly nav?: readonly NavItem<TRequirement>[];
  /** What the module adds to the pages of the others, created by `contribute()` */
  readonly slots?: readonly SlotContribution<TRequirement>[];
  /** Loads the translations, by language code. The keys are prefixed by the id of the module */
  readonly translations?: Readonly<Record<string, () => Promise<object>>>;
  /** Loads the class searching in the module */
  readonly search?: () => Promise<Type<SearchProvider<TRequirement>>>;
  /** Loads the class handling the notifications of the module */
  readonly notifications?: () => Promise<Type<NotificationHandler>>;
}

/** What a module library gives to `provideAppModules`. */
export interface AppModuleFeature {
  /** Descriptor of the module */
  readonly module: AppModule;
}

/** Injection token of the modules of the build, active or not. Provided by `provideAppModules`. */
export const APP_MODULES = new InjectionToken<readonly AppModule[]>('APP_MODULES');
