import { SearchGroup } from './search-group';
import { DEFAULT_SEARCH_SCOPE } from './search-scope';

import { injectCurrentModule, injectSearchProviders, SearchContext } from '@mgremy/core/modules';
import { MgButton } from '@mgremy/ng-primitives/button';
import { MgInput } from '@mgremy/ng-primitives/input';

import { TranslatePipe } from '@ngx-translate/core';

import {
  ChangeDetectionStrategy,
  Component,
  computed,
  debounced,
  inject,
  resource,
  signal,
} from '@angular/core';

const DEBOUNCE = 250;

/** Searches in the modules, everywhere or in the one of the current page */
@Component({
  selector: 'app-global-search',
  imports: [MgButton, MgInput, SearchGroup, TranslatePipe],
  templateUrl: './global-search.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'relative block',
    '(keydown.escape)': 'clear()',
  },
})
export class GlobalSearch {
  private readonly _providers = injectSearchProviders();
  private readonly _currentModule = injectCurrentModule();

  protected readonly scopes = ['global', 'module'] as const;
  protected readonly text = signal('');
  private readonly _query = debounced(() => this.text().trim(), DEBOUNCE);

  /** What is searched: follows the text once the user stops typing, empty as soon as the text is */
  protected readonly query = computed(() => (this.text().trim() ? this._query.value() : ''));

  protected readonly chosenScope = signal<SearchContext['scope']>(inject(DEFAULT_SEARCH_SCOPE));

  /** The current module, when it can be searched */
  protected readonly searchableModule = computed(() => {
    const id = this._currentModule()?.id;

    return id !== undefined && this._providers.available().includes(id) ? id : undefined;
  });
  protected readonly scope = computed(() =>
    this.searchableModule() === undefined ? 'global' : this.chosenScope()
  );

  // Loaded by the first search, not by the startup
  protected readonly loaded = resource({
    params: () => (this.query() ? this._providers.available() : undefined),
    loader: () => this._providers.load(),
  });

  protected readonly sources = computed(() => {
    const sources = this.loaded.hasValue() ? this.loaded.value() : [];

    return this.scope() === 'global'
      ? sources
      : sources.filter(({ module }) => module.id === this.searchableModule());
  });

  protected clear(): void {
    this.text.set('');
  }
}
