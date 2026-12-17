import { generateFiles, joinPathFragments, type Tree } from '@nx/devkit';

/**
 * Adds the continuous integration workflows to the workspace.
 *
 * @param tree The file tree of the workspace.
 */
export function addCi(tree: Tree) {
  generateFiles(tree, joinPathFragments(__dirname, '_files', 'add-ci'), '.', { tmpl: '' });
}
