import { visitNotIgnoredFiles, type Tree } from '@nx/devkit';
import { Project, QuoteKind, SourceFile } from 'ts-morph';

/** The TypeScript files of the workspace that use `@mgremy/core`, parsed in memory. */
export interface Sources {
  /** The in-memory project owning the files */
  project: Project;
  /** The files, in the order of the workspace */
  files: SourceFile[];
  /** Text of the files when they were read, to write back only those that changed */
  originals: Map<string, string>;
}

/**
 * Reads the TypeScript files that are not ignored by git and mention `@mgremy/core`.
 *
 * @param tree - The workspace
 * @returns The parsed files
 */
export function loadSources(tree: Tree): Sources {
  const project = new Project({
    useInMemoryFileSystem: true,
    skipAddingFilesFromTsConfig: true,
    skipFileDependencyResolution: true,
    // The workspaces made by the preset use single quotes
    manipulationSettings: { quoteKind: QuoteKind.Single },
  });
  const files: SourceFile[] = [];
  const originals = new Map<string, string>();

  visitNotIgnoredFiles(tree, '', (path) => {
    if (!path.endsWith('.ts') || path.endsWith('.d.ts')) return;

    const text = tree.read(path, 'utf-8');
    if (text === null || !text.includes('@mgremy/core')) return;

    originals.set(path, text);
    files.push(project.createSourceFile(path, text));
  });

  return { project, files, originals };
}

/**
 * Writes back the files whose text changed.
 *
 * @param tree - The workspace
 * @param sources - The files read by `loadSources`
 */
export function saveSources(tree: Tree, sources: Sources): void {
  for (const file of sources.files) {
    const path = file.getFilePath().replace(/^\//, '');

    if (file.getFullText() !== sources.originals.get(path)) tree.write(path, file.getFullText());
  }
}
