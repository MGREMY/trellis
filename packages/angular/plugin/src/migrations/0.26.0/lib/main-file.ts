import { CORE, localNameOf, namedImports, removeImport } from './imports';
import { moduleSpecifier } from './paths';

import { Node, SourceFile, SyntaxKind } from 'ts-morph';

/**
 * Checks that `main.ts` loads the runtime configuration of 0.25, which `loadConfig` replaces.
 *
 * @param file - The file bootstrapping the application
 * @returns `true` when it calls both `loadRuntimeConfig` and `provideRuntimeConfig`
 */
export function loadsRuntimeConfig(file: SourceFile): boolean {
  return ['loadRuntimeConfig', 'provideRuntimeConfig'].every((name) => localNameOf(file, CORE, name) !== undefined);
}

/**
 * Loads the configuration with the `loadConfig` and `provideConfig` of the platform file.
 *
 * @param file - The file bootstrapping the application
 * @param platform - Path of the platform file
 */
export function rewriteMain(file: SourceFile, platform: string): void {
  const renames: Record<string, string> = {
    loadRuntimeConfig: 'loadConfig',
    provideRuntimeConfig: 'provideConfig',
  };

  for (const [oldName, newName] of Object.entries(renames)) {
    const local = localNameOf(file, CORE, oldName);
    if (local === undefined) continue;

    for (const identifier of file.getDescendantsOfKind(SyntaxKind.Identifier)) {
      if (identifier.getText() === local && Node.isCallExpression(identifier.getParent())) {
        identifier.replaceWithText(newName);
      }
    }
  }

  for (const item of namedImports(file, CORE)) {
    if (item.imported in renames) removeImport(item);
  }

  file.addImportDeclaration({
    moduleSpecifier: moduleSpecifier(file.getFilePath().replace(/^\//, ''), platform),
    namedImports: ['loadConfig', 'provideConfig'],
  });
}
