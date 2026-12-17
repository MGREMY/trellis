import type { NormalizedOptions } from '../normalized-options';
import { addLibrary } from './add-library';

import { joinPathFragments, type Tree } from '@nx/devkit';

/**
 * Adds libs/platform: what connects the application to its back (configuration, session, permissions, errors,
 * pagination, translations).
 *
 * @param tree The file tree of the workspace.
 * @param options The normalized generator options.
 */
export async function addPlatform(tree: Tree, options: NormalizedOptions) {
  await addLibrary(tree, options, {
    folder: 'platform',
    tag: 'platform',
    templates: joinPathFragments(__dirname, '_files', 'add-platform'),
  });
}
