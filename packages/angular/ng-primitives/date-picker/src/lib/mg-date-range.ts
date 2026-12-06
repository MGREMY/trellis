/** Selected range of a date range picker: either bound is `undefined` until chosen */
export type MgDateRange<T> = {
  start: T | undefined;
  end: T | undefined;
};
