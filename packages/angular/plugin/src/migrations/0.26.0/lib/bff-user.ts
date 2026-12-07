import { CORE, CORE_MODELS, namedImports } from './imports';

import { SourceFile } from 'ts-morph';

/**
 * Imports `BffUser` from `@mgremy/core/models`, where it moved.
 *
 * @param file - The file
 */
export function moveBffUser(file: SourceFile): void {
  const imported = namedImports(file, CORE).find((item) => item.imported === 'BffUser');
  if (!imported) return;

  const declarationTypeOnly = imported.declaration.isTypeOnly();
  const specifierTypeOnly = imported.specifier.isTypeOnly();
  const alias = imported.local === imported.imported ? undefined : imported.local;
  const target = file
    .getImportDeclarations()
    .find(
      (item) =>
        item.getModuleSpecifierValue() === CORE_MODELS &&
        !item.isTypeOnly() &&
        !item.getNamespaceImport() &&
        item.getNamedImports().length > 0
    );

  if (target) {
    target.addNamedImport({
      name: 'BffUser',
      alias,
      isTypeOnly: declarationTypeOnly || specifierTypeOnly,
    });
  } else {
    file.addImportDeclaration({
      moduleSpecifier: CORE_MODELS,
      isTypeOnly: declarationTypeOnly,
      namedImports: [{ name: 'BffUser', alias, isTypeOnly: specifierTypeOnly }],
    });
  }

  if (imported.declaration.getNamedImports().length === 1) imported.declaration.remove();
  else imported.specifier.remove();
}
