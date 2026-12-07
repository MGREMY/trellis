import { DEFAULT_SEARCH_SCOPE } from './search/search-scope';
import { shellTranslations } from './shell-translations';

import { SearchContext } from '@mgremy/core/modules';

import { EnvironmentProviders, makeEnvironmentProviders } from '@angular/core';
import { SHELL_TRANSLATIONS } from '@sandbox/platform';

/** Options of `provideShell` */
export interface ShellOptions {
  /** Where the global search looks first, on a page of a module that can be searched. `global` by default */
  searchScope?: SearchContext['scope'];
}

/** Provides what the shell gives to the platform, and its options */
export function provideShell({ searchScope = 'global' }: ShellOptions = {}): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: SHELL_TRANSLATIONS, useValue: shellTranslations },
    { provide: DEFAULT_SEARCH_SCOPE, useValue: searchScope },
  ]);
}
