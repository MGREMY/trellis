import { removeDependenciesFromPackageJson, visitNotIgnoredFiles, type Tree } from '@nx/devkit';

const HTTP_LOADER = '@ngx-translate/http-loader';

/**
 * Removes `@ngx-translate/http-loader`, which `@mgremy/core` no longer uses, when no file of the workspace imports it.
 *
 * @param tree - The workspace
 */
export function removeHttpLoader(tree: Tree): void {
  if (!tree.exists('package.json')) return;

  let used = false;
  visitNotIgnoredFiles(tree, '', (path) => {
    if (used || path === 'package.json' || !/\.(?:[cm]?[jt]s|html)$/.test(path)) return;

    used = tree.read(path, 'utf-8')?.includes(HTTP_LOADER) ?? false;
  });

  if (!used) removeDependenciesFromPackageJson(tree, [HTTP_LOADER], [HTTP_LOADER]);
}
