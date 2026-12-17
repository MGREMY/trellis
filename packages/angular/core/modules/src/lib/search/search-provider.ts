import { Requirement } from '@mgremy/core/auth';
import { MaybeAsync } from '@mgremy/core/utils';

/** A result of the global search. */
export interface SearchResult {
  /** Text of the result */
  readonly title: string;
  /** Second line */
  readonly description?: string;
  /** Page of the result, as a URL or as router commands */
  readonly link: string | string[];
}

/** How a search was started. */
export interface SearchContext {
  /** Whether the user searches everywhere or only in the module */
  readonly scope: 'global' | 'module';
  /** Aborted when the results are not needed any more */
  readonly signal: AbortSignal;
}

/**
 * Searches in a module. Loaded at the first search, then kept for the session, with the `providers` of its module.
 */
export interface SearchProvider<TRequirement = Requirement> {
  /** Translation key of the group of results */
  readonly label: string;
  /** What the user must have to search, on top of the requirement of the module */
  readonly requirement?: TRequirement;

  /**
   * Searches in the module.
   *
   * @param query - Text typed by the user
   * @param context - Scope and cancellation of the search
   * @returns The results, the best first
   */
  search(query: string, context: SearchContext): MaybeAsync<SearchResult[]>;
}
