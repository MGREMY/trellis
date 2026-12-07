import { CORE, namedImports, removeImport } from './imports';

import { SourceFile, SyntaxKind } from 'ts-morph';

/**
 * Drops the `IEnvironment` type of an environment file: the schema of the application checks its values now.
 *
 * @param file - The environment file
 */
export function dropEnvironmentType(file: SourceFile): void {
  const imported = namedImports(file, CORE).find((item) => item.imported === 'IEnvironment');
  if (!imported) return;

  for (const declaration of file.getDescendantsOfKind(SyntaxKind.VariableDeclaration)) {
    if (declaration.getTypeNode()?.getText() === imported.local) declaration.removeType();
  }

  removeImport(imported);
}
