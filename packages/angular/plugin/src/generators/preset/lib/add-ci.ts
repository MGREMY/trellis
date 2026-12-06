import type { NormalizedOptions } from '../normalized-options';

import { generateFiles, joinPathFragments, type Tree } from '@nx/devkit';

/**
 * Adds the continuous integration workflows to the workspace.
 *
 * @param tree The file tree of the workspace.
 * @param options The normalized generator options.
 */
export function addCi(tree: Tree, options: NormalizedOptions) {
  generateFiles(tree, joinPathFragments(__dirname, '_files', 'add-ci'), '.', { tmpl: '' });
}
