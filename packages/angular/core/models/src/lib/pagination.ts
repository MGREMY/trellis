import * as z from 'zod';

/** Comparison applied by a `FilterRequest` to a property. */
export enum FilterRequestOperator {
  Equal = 0,
  NotEqual = 1,
  LessThan = 2,
  LessThanOrEqual = 3,
  GreaterThan = 4,
  GreaterThanOrEqual = 5,
  Contains = 6,
  NotContains = 7,
  StartWith = 8,
  EndWith = 9,
}

/** How a `FilterRequest` combines with the others: `And` or `Or`. */
export enum FilterRequestLogic {
  And = 0,
  Or = 1,
}

/** Filter on one property of `T`, optionally with nested filters. */
export type FilterRequest<T> = {
  propertyName: keyof T;
  filterOperator: FilterRequestOperator;
  value: string;
  filterLogic: FilterRequestLogic;
  filters?: FilterRequest<T>[] | undefined;
};

/** Sort on one property of `T`, ascending or descending. */
export type SortRequest<T> = {
  propertyName: keyof T;
  isDescending: boolean;
};

/** Request for one page of `T`, with optional sorts and filters. */
export type PaginationRequest<T> = {
  pageNumber: number;
  pageSize: number;
  sortRequests?: SortRequest<T>[] | undefined;
  filterRequests?: FilterRequest<T>[] | undefined;
};

/** One page of `T` returned by the API, with its paging information. */
export type PaginationResponse<T> = {
  pageNumber: number;
  pageSize: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
  totalPages: number;
  data: T[];
};

/**
 * Builds the schema of a `PaginationResponse` whose items match `itemSchema`.
 *
 * @param itemSchema - Schema of one item of the page
 * @returns The schema of the page
 */
// eslint-disable-next-line @typescript-eslint/no-explicit-any
export const ZPaginationResponse = <T extends z.ZodType<any, any>>(itemSchema: T) =>
  z.object({
    pageNumber: z.number(),
    pageSize: z.number(),
    hasNextPage: z.boolean(),
    hasPreviousPage: z.boolean(),
    totalPages: z.number(),
    data: z.array(itemSchema),
  });
