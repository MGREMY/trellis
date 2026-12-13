import { MaybeAsync, toPromise } from '@mgremy/core/utils';

import {
  computed,
  effect,
  EnvironmentInjector,
  inject,
  runInInjectionContext,
  Signal,
  signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import {
  ActivatedRoute,
  ActivatedRouteSnapshot,
  OutletContext,
  PRIMARY_OUTLET,
  Route,
  Router,
} from '@angular/router';

/**
 * Finds the label of a page that depends on its route, in the `data.breadcrumb` of the route. Runs in an injection context
 * that has the providers of the route.
 *
 * @example
  const userName: BreadcrumbResolver = (route) =>
    inject(UsersClient).get(route.params['id']).pipe(map((user) => user.name));

  { path: ':id', component: UserDetail, data: { breadcrumb: userName } }
 */
export type BreadcrumbResolver = (route: ActivatedRouteSnapshot) => MaybeAsync<string>;

/** A page of the breadcrumb. */
export interface BreadcrumbItem {
  /** Translation key or text */
  readonly label: string;
  /** URL of the page, encoded, as `Router.parseUrl` expects it */
  readonly url: string;
}

interface Entry {
  readonly config: Route;
  readonly url: string;
  readonly label: WritableSignal<string | undefined>;
}

/**
 * Injects the breadcrumb of the current page, from the `data.breadcrumb` of its route and of the parents: a translation key,
 * a text or a `BreadcrumbResolver`. A page whose label is not known yet, or whose resolver fails, is left out.
 *
 * @returns The pages, from the root to the current one
 *
 * @example
  protected readonly breadcrumb = injectBreadcrumb();
 */
export function injectBreadcrumb(): Signal<readonly BreadcrumbItem[]> {
  const router = inject(Router);
  const injector = inject(EnvironmentInjector);
  const entries = signal<readonly Entry[]>([]);

  effect(() => {
    if (!router.lastSuccessfulNavigation()) return;

    untracked(() => entries.set(createEntries(router.routerState.root, entries(), injector)));
  });

  return computed(() =>
    entries().flatMap(({ label, url }) => {
      const text = label();

      return text === undefined ? [] : [{ label: text, url }];
    })
  );
}

function createEntries(
  root: ActivatedRoute,
  previous: readonly Entry[],
  injector: EnvironmentInjector
): Entry[] {
  const entries: Entry[] = [];
  const segments: string[] = [];
  let route: ActivatedRoute | undefined = root;

  while (route) {
    const { snapshot }: ActivatedRoute = route;
    const config = snapshot.routeConfig;
    // Not `snapshot.data`, which also has the data inherited from the parents
    const breadcrumb: string | BreadcrumbResolver | undefined = config?.data?.['breadcrumb'];

    segments.push(...snapshot.url.map(String));

    if (config && breadcrumb !== undefined) {
      const url = `/${segments.join('/')}`;
      // The label stays while it is resolved again, when only a child or the query parameters have changed
      const known = previous.find((entry) => entry.config === config && entry.url === url);
      const label = signal(known?.label());

      if (typeof breadcrumb === 'string') label.set(breadcrumb);
      else resolveLabel(label, breadcrumb, route, injector);

      entries.push({ config, url, label });
    }

    route = route.children.find((child) => child.outlet === PRIMARY_OUTLET);
  }

  return entries;
}

// Each navigation has its own labels: the late answer of a page that was left changes nothing on screen
function resolveLabel(
  label: WritableSignal<string | undefined>,
  resolver: BreadcrumbResolver,
  route: ActivatedRoute,
  rootInjector: EnvironmentInjector
): void {
  const fail = (error: unknown) => {
    label.set(undefined);
    console.error('Breadcrumb: the resolver has failed', error);
  };

  // The only public way to reach the injector of a route
  const context = new OutletContext(rootInjector);
  context.route = route;

  try {
    const result = runInInjectionContext(context.injector, () => resolver(route.snapshot));

    if (typeof result === 'string') label.set(result);
    else toPromise(result).then((text) => label.set(text), fail);
  } catch (error) {
    fail(error);
  }
}
