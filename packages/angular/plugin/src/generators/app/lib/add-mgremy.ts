import type { NormalizedOptions } from '../normalized-options';

import { generateFiles, getWorkspaceLayout, joinPathFragments, type Tree } from '@nx/devkit';

import { readFileSync } from 'fs';

/**
 * Adds the @mgremy setup to the application: styles, font and minimal root component.
 *
 * @param tree The file tree of the workspace.
 * @param options The normalized generator options.
 */
export function addMgremy(tree: Tree, options: NormalizedOptions) {
  const appDir = joinPathFragments(getWorkspaceLayout(tree).appsDir, options.name);

  generateFiles(tree, joinPathFragments(__dirname, '_files', 'add-mgremy'), appDir, {
    tmpl: '',
    ...options,
  });

  // Bundled by the build (url() in styles.css): the font gets a hashed, cacheable name
  tree.write(
    joinPathFragments(appDir, 'src', 'fonts', 'roboto.ttf'),
    readFileSync(joinPathFragments(__dirname, '_files', 'roboto.ttf'))
  );

  // Replaced by src/styles/styles.css and the App component, whose template is inline
  tree.delete(joinPathFragments(appDir, 'src', 'styles.css'));
  tree.delete(joinPathFragments(appDir, 'src', 'app', 'app.css'));
  tree.delete(joinPathFragments(appDir, 'src', 'app', 'app.html'));
  tree.delete(joinPathFragments(appDir, 'src', 'app', 'nx-welcome.ts'));
}
