import { loadSources, saveSources } from './source-files';
import { Warnings } from './warnings';

import { type Tree } from '@nx/devkit';
import { createTreeWithEmptyWorkspace } from '@nx/devkit/testing';
import { format } from 'prettier';
import { SourceFile } from 'ts-morph';

/**
 * Creates a virtual workspace holding some files.
 *
 * @param files - The content of the files, by path
 * @returns The workspace
 */
export function createWorkspace(files: Record<string, string> = {}): Tree {
  const tree = createTreeWithEmptyWorkspace({ layout: 'apps-libs' });

  for (const [path, content] of Object.entries(files)) tree.write(path, content);

  return tree;
}

/**
 * Formats a file the way a workspace made by the preset does, to compare it with what is expected.
 *
 * @param tree - The workspace
 * @param path - The file
 * @returns The formatted content
 */
export async function formatted(tree: Tree, path: string): Promise<string> {
  const content = tree.read(path, 'utf-8');
  if (content === null) throw new Error(`${path} does not exist`);

  return formatText(content, path);
}

/**
 * Formats a text the way a workspace made by the preset does.
 *
 * @param text - The text
 * @param path - The path it would have, to know the language
 * @returns The formatted text
 */
export async function formatText(text: string, path: string): Promise<string> {
  const parser = path.endsWith('.json') ? 'json' : path.endsWith('.html') ? 'angular' : 'typescript';

  const result = await format(text, {
    parser,
    printWidth: 100,
    singleQuote: true,
    trailingComma: 'es5',
    bracketSameLine: true,
  });

  // The migration does not keep the blank line after the imports it removes: the sort of the imports of
  // the workspace puts it back
  return result.replace(/\n\n+/g, '\n');
}

/**
 * Runs a rewrite on one TypeScript file of a virtual workspace.
 *
 * @param source - The content of the file
 * @param rewrite - The rewrite to run
 * @param files - Other files of the workspace (templates for instance), by path
 * @returns The formatted file, the warnings and the workspace
 */
export async function rewriteFile(
  source: string,
  rewrite: (file: SourceFile, warnings: Warnings, tree: Tree) => void,
  files: Record<string, string> = {}
): Promise<{ text: string; warnings: string[]; tree: Tree }> {
  const path = 'apps/shop/src/app/feature.ts';
  const tree = createWorkspace({ ...files, [path]: source });
  const sources = loadSources(tree);
  const warnings = new Warnings();

  for (const file of sources.files) rewrite(file, warnings, tree);
  saveSources(tree, sources);

  return {
    text: await formatted(tree, path),
    warnings: warnings.items.map(({ file, line, message }) => `${file}:${line} ${message}`),
    tree,
  };
}
