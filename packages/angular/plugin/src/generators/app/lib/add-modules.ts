import type { NormalizedOptions } from '../normalized-options';
import { addLibrary } from './add-library';

import { joinPathFragments, type Tree } from '@nx/devkit';

/** The modules that every application has: its users, their roles and their notifications */
const NATIVE_MODULES = ['users', 'roles', 'notifications'];

/**
 * Adds the native modules under libs/modules, each one split the same way: `model` (what the other modules may
 * import), `data-access` (its endpoints) and `feature` (its descriptor, pages and translations).
 *
 * @param tree The file tree of the workspace.
 * @param options The normalized generator options.
 */
export async function addModules(tree: Tree, options: NormalizedOptions) {
  for (const id of NATIVE_MODULES) {
    for (const part of ['model', 'data-access', 'feature'] as const) {
      await addLibrary(tree, options, {
        folder: `modules/${id}/${part}`,
        tag: part === 'model' ? 'module-model' : 'module',
        templates: joinPathFragments(__dirname, '_files', 'modules', id, part),
      });
    }
  }
}
