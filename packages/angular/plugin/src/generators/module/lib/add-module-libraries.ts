import { addLibrary } from '../../app/lib/add-library';
import type { NormalizedOptions } from '../normalized-options';

import { joinPathFragments, type Tree } from '@nx/devkit';

/**
 * Adds the three libraries of the module under libs/modules/<id>: `model` (its permissions, what the other modules may
 * import), `data-access` (empty) and `feature` (its descriptor, with no route and no translation yet).
 *
 * @param tree The file tree of the workspace.
 * @param options The normalized generator options.
 */
export async function addModuleLibraries(tree: Tree, options: NormalizedOptions) {
  for (const part of ['model', 'data-access', 'feature'] as const) {
    await addLibrary(tree, options, {
      folder: `modules/${options.id}/${part}`,
      tag: part === 'model' ? 'module-model' : 'module',
      templates: joinPathFragments(__dirname, '_files', part),
    });
  }
}
