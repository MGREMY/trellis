import type { NormalizedOptions } from '../normalized-options';

import { applicationGenerator, E2eTestRunner, UnitTestRunner } from '@nx/angular/generators';
import { getWorkspaceLayout, joinPathFragments, type Tree } from '@nx/devkit';

/**
 * Generates the base Angular application: standalone, zoneless, built by esbuild, tested by Vitest, without SSR
 * and without end-to-end tests.
 *
 * @param tree The file tree of the workspace.
 * @param options The normalized generator options.
 */
export async function addAngularApp(tree: Tree, options: NormalizedOptions) {
  await applicationGenerator(tree, {
    name: options.name,
    directory: joinPathFragments(getWorkspaceLayout(tree).appsDir, options.name),
    prefix: options.prefix,
    tags: options.tags,
    standalone: true,
    zoneless: true,
    bundler: 'esbuild',
    ssr: false,
    linter: 'eslint',
    unitTestRunner: UnitTestRunner.VitestAngular,
    e2eTestRunner: E2eTestRunner.None,
    skipTests: false,
    // The app generator formats every generated file once, at the end
    skipFormat: true,
  });
}
