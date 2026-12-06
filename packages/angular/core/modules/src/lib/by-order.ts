/** Compares two items by `order`, those without any being last. */
export function byOrder(a: { readonly order?: number }, b: { readonly order?: number }): number {
  if (a.order === b.order) return 0;

  return (a.order ?? Infinity) < (b.order ?? Infinity) ? -1 : 1;
}
