import type { NormalizedOptions } from '../normalized-options';
import { addLibrary } from './add-library';

import { joinPathFragments, type Tree } from '@nx/devkit';

/**
 * Adds libs/shell: what surrounds every page (layout, navigation, breadcrumb, search, preferences) and the pages
 * "not found" and "access denied". It sees the modules only at runtime, through the module registry.
 *
 * @param tree The file tree of the workspace.
 * @param options The normalized generator options.
 */
export async function addShell(tree: Tree, options: NormalizedOptions) {
  await addLibrary(tree, options, {
    folder: 'shell',
    tag: 'shell',
    templates: joinPathFragments(__dirname, '_files', 'add-shell'),
  });
}
