import { Identifier, ImportDeclaration, ImportSpecifier, Node, SourceFile, SyntaxKind } from 'ts-morph';

/** The main entry point of `@mgremy/core`. */
export const CORE = '@mgremy/core';
/** The entry point of the guards of 0.25, which no longer exists. */
export const CORE_GUARDS = '@mgremy/core/guards';
/** The entry point of the models. */
export const CORE_MODELS = '@mgremy/core/models';
/** The entry point of the translations. */
export const CORE_TRANSLATION = '@mgremy/core/translation';

/** A named import of a file. */
export interface NamedImport {
  /** Name exported by the module */
  imported: string;
  /** Name used in the file (the alias when there is one) */
  local: string;
  specifier: ImportSpecifier;
  declaration: ImportDeclaration;
}

/**
 * Lists the named imports of a module.
 *
 * @param file - The file
 * @param module - The module specifier
 * @returns The imports, type-only ones included
 */
export function namedImports(file: SourceFile, module: string): NamedImport[] {
  return file
    .getImportDeclarations()
    .filter((declaration) => declaration.getModuleSpecifierValue() === module)
    .flatMap((declaration) =>
      declaration.getNamedImports().map((specifier) => ({
        imported: specifier.getName(),
        local: specifier.getAliasNode()?.getText() ?? specifier.getName(),
        specifier,
        declaration,
      }))
    );
}

/**
 * Tells the name under which a file uses what a module exports.
 *
 * @param file - The file
 * @param module - The module specifier
 * @param name - The exported name
 * @returns The local name (the alias when there is one), `undefined` when it is not imported
 */
export function localNameOf(file: SourceFile, module: string, name: string): string | undefined {
  return namedImports(file, module).find((item) => item.imported === name)?.local;
}

/**
 * Tells whether an identifier is a use of a name, and not the name of a property or a member.
 *
 * @param identifier - The identifier
 * @returns `true` for a reference to a variable, a function, a class...
 */
export function isReference(identifier: Identifier): boolean {
  const parent = identifier.getParent();

  if (identifier.getFirstAncestorByKind(SyntaxKind.ImportDeclaration)) return false;
  if (Node.isPropertyAccessExpression(parent)) return parent.getNameNode() !== identifier;
  if (Node.isQualifiedName(parent)) return parent.getLeft() === identifier;

  if (
    Node.isPropertyAssignment(parent) ||
    Node.isPropertyDeclaration(parent) ||
    Node.isPropertySignature(parent) ||
    Node.isMethodDeclaration(parent) ||
    Node.isMethodSignature(parent) ||
    Node.isEnumMember(parent)
  ) {
    return parent.getNameNode() !== identifier;
  }

  return true;
}

/**
 * Lists the uses of a name in a file.
 *
 * @param file - The file
 * @param name - The local name
 * @returns The identifiers, the imports left out
 */
export function referencesTo(file: SourceFile, name: string): Identifier[] {
  return file
    .getDescendantsOfKind(SyntaxKind.Identifier)
    .filter((identifier) => identifier.getText() === name && isReference(identifier));
}

/**
 * Tells whether a name is already used in a file, as a declaration or as a reference.
 *
 * @param file - The file
 * @param name - The name
 * @returns `true` when a new declaration with this name could clash
 */
export function isNameTaken(file: SourceFile, name: string): boolean {
  return (
    file
      .getImportDeclarations()
      .some((declaration) =>
        [
          declaration.getDefaultImport()?.getText(),
          declaration.getNamespaceImport()?.getText(),
          ...declaration.getNamedImports().map((item) => item.getAliasNode()?.getText() ?? item.getName()),
        ].includes(name)
      ) || referencesTo(file, name).length > 0
  );
}

/**
 * Imports a name from a module, unless the file already does.
 *
 * @param file - The file
 * @param module - The module specifier
 * @param name - The exported name
 * @returns The local name
 */
export function addImport(file: SourceFile, module: string, name: string): string {
  const existing = namedImports(file, module).find(
    (item) => item.imported === name && !item.declaration.isTypeOnly() && !item.specifier.isTypeOnly()
  );
  if (existing) return existing.local;

  const declaration = file
    .getImportDeclarations()
    .find(
      (item) =>
        item.getModuleSpecifierValue() === module &&
        !item.isTypeOnly() &&
        !item.getNamespaceImport() &&
        item.getNamedImports().length > 0
    );

  if (declaration) declaration.addNamedImport(name);
  else file.addImportDeclaration({ moduleSpecifier: module, namedImports: [name] });

  return name;
}

/**
 * Removes a named import, and the import declaration when nothing else is imported by it.
 *
 * @param item - The import
 */
export function removeImport(item: NamedImport): void {
  const { declaration, specifier } = item;

  if (declaration.getNamedImports().length === 1 && !declaration.getDefaultImport()) {
    declaration.remove();
  } else {
    specifier.remove();
  }
}

/**
 * Removes the imports of a module that are no longer used by the file.
 *
 * @param file - The file
 * @param module - The module specifier
 * @param names - The exported names to look at, the other imports are left alone
 */
export function removeUnusedImports(file: SourceFile, module: string, names: string[]): void {
  for (const item of namedImports(file, module)) {
    if (names.includes(item.imported) && referencesTo(file, item.local).length === 0) {
      removeImport(item);
    }
  }
}
