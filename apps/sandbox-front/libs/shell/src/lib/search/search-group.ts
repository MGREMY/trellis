import { untilAborted } from './until-aborted';

import { ModuleSearchProvider, SearchContext } from '@mgremy/core/modules';

import { TranslatePipe } from '@ngx-translate/core';

import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  resource,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { toUrlTree } from '@sandbox/platform';

const TIMEOUT = 3000;

/** Results of one module: a slow or failing module does not hold the others back */
@Component({
  selector: 'app-search-group',
  imports: [RouterLink, TranslatePipe],
  templateUrl: './search-group.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchGroup {
  private readonly _router = inject(Router);

  readonly source = input.required<ModuleSearchProvider>();
  readonly query = input.required<string>();
  readonly scope = input.required<SearchContext['scope']>();

  /** A result has been chosen */
  readonly selected = output();

  protected readonly results = resource({
    params: () => ({
      provider: this.source().provider,
      query: this.query(),
      scope: this.scope(),
    }),
    loader: ({ params: { provider, query, scope }, abortSignal }) => {
      const signal = AbortSignal.any([abortSignal, AbortSignal.timeout(TIMEOUT)]);

      return untilAborted(provider.search(query, { scope, signal }), signal);
    },
  });

  protected readonly items = computed(() =>
    (this.results.hasValue() ? this.results.value() : []).map((result) => ({
      ...result,
      link: toUrlTree(this._router, result.link),
    }))
  );
}
