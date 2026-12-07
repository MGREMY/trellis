import { planAppConfig, Unsupported } from './app-config';
import { findConfigJson, renameConfigKeys } from './config-json';
import { dropEnvironmentType } from './environment-files';
import { addImport, CORE, localNameOf, removeUnusedImports } from './imports';
import { loadsRuntimeConfig, rewriteMain } from './main-file';
import { moduleSpecifier, projectRootOf } from './paths';
import { platformFile } from './platform-file';
import { type Sources } from './source-files';
import { Warnings } from './warnings';

import { type Tree } from '@nx/devkit';
import { Node, SourceFile, SyntaxKind } from 'ts-morph';

import { dirname, join } from 'node:path/posix';

/** The applications of the workspace that now have a platform file. */
export interface MigratedApplications {
  /** Path of the platform file, by root of the project */
  platforms: Map<string, string>;
  /** Whether an application could not be migrated */
  skipped: boolean;
}

/**
 * Moves the applications of 0.25 to the factories of 0.26: writes their `platform.ts`, and rewrites their
 * application configuration, `main.ts`, environments and `config.json`. An application is rewritten as a whole or not
 * at all.
 *
 * @param tree - The workspace
 * @param sources - The TypeScript files using `@mgremy/core`
 * @param warnings - Receives what could not be rewritten
 * @returns The applications that were migrated
 */
export function migrateApplications(tree: Tree, sources: Sources, warnings: Warnings): MigratedApplications {
  const result: MigratedApplications = { platforms: new Map(), skipped: false };

  for (const file of sources.files) {
    const path = toPath(file);
    const plan = planAppConfig(file);
    if (plan === undefined) continue;

    const fail = (node: Node, reason: string) => {
      warnings.addAt(
        node,
        `${reason}: move the application to createConfig, createAuth and provideTranslation by hand, see the migration guide of 0.26`
      );
      result.skipped = true;
    };

    if (plan instanceof Unsupported) {
      fail(plan.node, plan.reason);
      continue;
    }

    const directory = dirname(path);
    const platform = join(directory, 'platform.ts');
    const main = [join(dirname(directory), 'main.ts'), join(directory, 'main.ts')]
      .map((candidate) => sources.files.find((item) => toPath(item) === candidate))
      .find((item) => item !== undefined);
    const root = projectRootOf(tree, path) ?? dirname(dirname(directory));
    const environments = join(directory, plan.platform.environment);

    if (tree.exists(platform)) {
      fail(file, `${platform} already exists`);
    } else if (!main || !loadsRuntimeConfig(main)) {
      fail(file, 'main.ts does not call loadRuntimeConfig and provideRuntimeConfig');
    } else {
      plan.apply();
      tree.write(platform, platformFile(plan.platform));
      rewriteMain(main, platform);

      for (const environment of sources.files) {
        if (dirname(toPath(environment)) === dirname(environments)) dropEnvironmentType(environment);
      }

      const config = findConfigJson(tree, root);
      if (config && !renameConfigKeys(tree, config)) {
        warnings.add(
          config,
          0,
          'is not a JSON object: rename API_URL to apiUrl and DEFAULT_LANGUAGE to defaultLanguage'
        );
      }

      result.platforms.set(root, platform);
    }
  }

  return result;
}

/**
 * Reads the configuration with `injectConfig()` in the files of the migrated applications.
 *
 * @param sources - The TypeScript files using `@mgremy/core`
 * @param applications - The applications that were migrated
 */
export function rewriteConfigService(sources: Sources, applications: MigratedApplications): void {
  for (const file of sources.files) {
    const token = localNameOf(file, CORE, 'CONFIG_SERVICE');
    const path = toPath(file);
    const application = [...applications.platforms].find(([root]) => path.startsWith(`${root}/`));
    if (token === undefined || application === undefined) continue;

    const inject = localNameOf(file, '@angular/core', 'inject') ?? 'inject';
    const calls = file
      .getDescendantsOfKind(SyntaxKind.CallExpression)
      .filter(
        (call) =>
          call.getExpression().getText() === inject &&
          call.getArguments().length === 1 &&
          call.getArguments()[0].getText() === token
      );
    if (calls.length === 0) continue;

    const injectConfig = addImport(file, moduleSpecifier(path, application[1]), 'injectConfig');

    for (const call of calls.reverse()) call.replaceWithText(`${injectConfig}()`);
    removeUnusedImports(file, CORE, ['CONFIG_SERVICE']);
  }
}

function toPath(file: SourceFile): string {
  return file.getFilePath().replace(/^\//, '');
}
