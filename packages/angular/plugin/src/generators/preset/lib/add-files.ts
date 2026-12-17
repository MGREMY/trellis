import { generateFiles, joinPathFragments, type Tree } from '@nx/devkit';

/**
 * Adds the base files of the workspace.
 *
 * @param tree The file tree of the workspace.
 */
export function addFiles(tree: Tree) {
  generateFiles(tree, joinPathFragments(__dirname, '_files', 'add-files'), '.', { tmpl: '' });

  // dependency-cruiser (lint:deps) reads both folders: they must exist before the first library
  for (const folder of ['apps', 'libs']) {
    if (!tree.exists(folder)) {
      tree.write(joinPathFragments(folder, '.gitkeep'), '');
    }
  }
}
