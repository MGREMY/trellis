import { FilterRequestOperator } from './pagination';

/** Filter a user can apply to a property of `T`: its allowed operators and value type. */
export type PossibleFilter<T> = {
  property: keyof T;
  operators: FilterRequestOperator[];
  type: 'text' | 'guid' | 'number' | 'date' | 'boolean';
};
