import * as z from 'zod';

/** Comparison applied by a `FilterRequest` to a property */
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

/** How a `FilterRequest` combines with the others */
export enum FilterRequestLogic {
  And = 0,
  Or = 1,
}

/** Filter on one property of `T`, optionally with nested filters */
export type FilterRequest<T> = {
  propertyName: keyof T;
  filterOperator: FilterRequestOperator;
  value: string;
  filterLogic: FilterRequestLogic;
  filters?: FilterRequest<T>[];
};

/** Sort on one property of `T` */
export type SortRequest<T> = {
  propertyName: keyof T;
  isDescending: boolean;
};

/** Request for one page of `T`, the body of a `QUERY` */
export type PaginationRequest<T> = {
  pageNumber: number;
  pageSize: number;
  sortRequests?: SortRequest<T>[];
  filterRequests?: FilterRequest<T>[];
};

/** One page of `T` returned by the API */
export type PaginationResponse<T> = {
  pageNumber: number;
  pageSize: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
  totalPages: number;
  data: T[];
};

/** Builds the schema of a page whose items match `itemSchema` */
export const ZPaginationResponse = <T extends z.ZodType>(itemSchema: T) =>
  z.object({
    pageNumber: z.number(),
    pageSize: z.number(),
    hasNextPage: z.boolean(),
    hasPreviousPage: z.boolean(),
    totalPages: z.number(),
    data: z.array(itemSchema),
  });
