import { getProjects, type Tree } from '@nx/devkit';

import { dirname, relative } from 'node:path/posix';

/**
 * Writes the module specifier to import a file from another one.
 *
 * @param from - Path of the importing file
 * @param to - Path of the imported file
 * @returns The relative specifier, without the extension
 */
export function moduleSpecifier(from: string, to: string): string {
  const specifier = relative(dirname(from), to.replace(/\.ts$/, ''));

  return specifier.startsWith('.') ? specifier : `./${specifier}`;
}

/**
 * Finds the root of the project a file belongs to.
 *
 * @param tree - The workspace
 * @param path - Path of the file
 * @returns The root of the deepest project holding it, `undefined` when none does
 */
export function projectRootOf(tree: Tree, path: string): string | undefined {
  const roots = [...getProjects(tree).values()]
    .map((project) => project.root)
    .filter((root) => root !== '.' && path.startsWith(`${root}/`));

  return roots.sort((a, b) => b.length - a.length)[0];
}
