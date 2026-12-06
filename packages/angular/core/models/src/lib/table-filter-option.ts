import { PossibleFilter } from './possible-filter';

/** Filtering options of a table of `T`: the default filter, the translation key of the object and the possible filters. */
export type TableFilterOption<T> = {
  defaultFilterProperty: keyof T;
  defaultFilterValue: string;
  objectTranslationKey: string;
  possibleFilters: PossibleFilter<T>[];
};
