import { SearchContext } from '@mgremy/core/modules';

import { InjectionToken } from '@angular/core';

/** Scope of the search before the user chooses one, given by `provideShell()` */
export const DEFAULT_SEARCH_SCOPE = new InjectionToken<SearchContext['scope']>(
  'DEFAULT_SEARCH_SCOPE'
);
