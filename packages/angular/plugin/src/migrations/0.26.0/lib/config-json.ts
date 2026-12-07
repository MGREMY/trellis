import { type Tree } from '@nx/devkit';

const KEYS = new Map([
  ['API_URL', 'apiUrl'],
  ['DEFAULT_LANGUAGE', 'defaultLanguage'],
]);

/**
 * Finds the runtime configuration file of an application.
 *
 * @param tree - The workspace
 * @param root - The root of the project
 * @returns Its path, `undefined` when there is none
 */
export function findConfigJson(tree: Tree, root: string): string | undefined {
  return [`${root}/public/assets/config.json`, `${root}/src/assets/config.json`].find((path) => tree.exists(path));
}

/**
 * Renames the keys of the runtime configuration (`API_URL` becomes `apiUrl`, `DEFAULT_LANGUAGE` becomes
 * `defaultLanguage`), keeping their values, their order and every other key.
 *
 * @param tree - The workspace
 * @param path - Path of the file
 * @returns `false` when the file is not a JSON object
 */
export function renameConfigKeys(tree: Tree, path: string): boolean {
  let config: unknown;

  try {
    config = JSON.parse(tree.read(path, 'utf-8') ?? '');
  } catch {
    return false;
  }
  if (typeof config !== 'object' || config === null || Array.isArray(config)) return false;

  const renamed = Object.fromEntries(
    Object.entries(config).map(([key, value]) => {
      const next = KEYS.get(key);

      return [next !== undefined && !(next in config) ? next : key, value];
    })
  );

  if (Object.keys(renamed).some((key, index) => key !== Object.keys(config)[index])) {
    tree.write(path, `${JSON.stringify(renamed, null, 2)}\n`);
  }

  return true;
}
