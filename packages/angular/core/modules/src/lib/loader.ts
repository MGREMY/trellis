/**
 * Loads a part of a module, typically with an `import()`. The file may give it as its default export, which spares the
 * `.then`: `() => import('./posts.routes')`.
 */
export type Loader<T> = () => Promise<T | { readonly default: T }>;

/**
 * Runs a loader and gives what it loaded, taken out of the default export when the file has one.
 *
 * @param loader - The loader
 * @returns What was loaded
 */
export async function load<T>(loader: Loader<T>): Promise<T> {
  const loaded = await loader();

  // A class or a list is never a file: only an object can be one
  return typeof loaded === 'object' &&
    loaded !== null &&
    !Array.isArray(loaded) &&
    'default' in loaded
    ? (loaded as { readonly default: T }).default
    : (loaded as T);
}
