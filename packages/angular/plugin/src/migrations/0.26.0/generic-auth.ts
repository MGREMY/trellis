import { migrateApplications, rewriteConfigService } from './lib/application';
import { moveBffUser } from './lib/bff-user';
import { updateEnvironmentRule } from './lib/dependency-cruiser';
import { rewriteHasRoles } from './lib/has-roles';
import { removeHttpLoader } from './lib/package-json';
import { reportRemovedSymbols } from './lib/removed-symbols';
import { rewriteRouteGuards } from './lib/route-guards';
import { loadSources, saveSources } from './lib/source-files';
import { Warnings } from './lib/warnings';

import { formatFiles, type Tree } from '@nx/devkit';

const TITLE = '0.26.0-generic-auth';

/**
 * Moves a workspace of 0.25 to the generic authentication, authorization and configuration of 0.26. What it cannot
 * rewrite is left as it is and listed at the end.
 *
 * @param tree - The workspace
 */
export function migrate(tree: Tree): void {
  const warnings = new Warnings();
  const sources = loadSources(tree);

  for (const file of sources.files) {
    rewriteRouteGuards(file, warnings);
    rewriteHasRoles(file, warnings, tree);
  }

  const applications = migrateApplications(tree, sources, warnings);
  rewriteConfigService(sources, applications);

  for (const file of sources.files) {
    moveBffUser(file);
    reportRemovedSymbols(file, warnings);
  }

  saveSources(tree, sources);
  removeHttpLoader(tree);

  if (!applications.skipped && !updateEnvironmentRule(tree)) {
    warnings.add(
      'dependency-cruiser.mjs',
      0,
      'the rule only-app-config-to-environment is not the generated one: let platform.ts read the environment (only-platform-to-environment)'
    );
  }

  warnings.report(TITLE);
}

/**
 * The migration `0.26.0-generic-auth`.
 *
 * @param tree - The workspace
 */
export default async function genericAuth(tree: Tree): Promise<void> {
  migrate(tree);
  await formatFiles(tree);
}
