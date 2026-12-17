import { libraryGenerator, UnitTestRunner } from '@nx/angular/generators';
import { generateFiles, joinPathFragments, offsetFromRoot, type Tree } from '@nx/devkit';

/** A library of the application, under libs/ */
export interface Library {
  /** Folder under libs/ (`platform`, `modules/users/model`) */
  readonly folder: string;
  /** Tag read by the module boundaries rule */
  readonly tag: 'platform' | 'shell' | 'module' | 'module-model';
  /** Folder of its templates, an absolute path */
  readonly templates: string;
}

/** Values read by the templates: the selector prefix at least, and any other name they use */
export interface LibraryOptions {
  readonly prefix: string;
}

/**
 * Generates a library with its templates in place of the example component of Nx. A library that already exists,
 * generated with another application of the workspace, is left untouched.
 *
 * @param tree The file tree of the workspace.
 * @param options The values read by the templates.
 * @param library The library to generate.
 */
export async function addLibrary(tree: Tree, options: LibraryOptions, library: Library) {
  const directory = joinPathFragments('libs', library.folder);
  if (tree.exists(directory)) return;

  // The modules are imported without their folder: @libs/users/model
  const path = library.folder.replace(/^modules\//, '');

  await libraryGenerator(tree, {
    directory,
    // Unique in the workspace: users-model, roles-model...
    name: path.replace(/\//g, '-'),
    importPath: `@libs/${path}`,
    prefix: options.prefix,
    tags: library.tag,
    standalone: true,
    linter: 'eslint',
    // vitest-angular needs a buildable library: these ones are only built with the application
    unitTestRunner: UnitTestRunner.VitestAnalog,
    skipFormat: true,
  });

  // Replaced by the templates; the workspace has no markdown documentation
  tree.delete(joinPathFragments(directory, 'src', 'lib'));
  tree.delete(joinPathFragments(directory, 'README.md'));

  generateFiles(tree, joinPathFragments(__dirname, '_files', 'library'), directory, {
    tmpl: '',
    ...options,
    offset: offsetFromRoot(directory),
  });
  generateFiles(tree, library.templates, directory, {
    tmpl: '',
    ...options,
  });

  // The only generated test: every language has the same keys
  if (tree.exists(joinPathFragments(directory, 'src', 'i18n', 'en-US.json'))) {
    generateFiles(tree, joinPathFragments(__dirname, '_files', 'translations-spec'), directory, { tmpl: '' });
  }
  allowNoTests(tree, directory);
}

/** A library without translations has no test yet: its test target must not fail */
function allowNoTests(tree: Tree, directory: string) {
  const viteConfig = joinPathFragments(directory, 'vite.config.mts');
  const content = tree.read(viteConfig, 'utf-8');

  if (content?.includes('test: {') && !content.includes('passWithNoTests')) {
    tree.write(viteConfig, content.replace('test: {', 'test: {\n    passWithNoTests: true,'));
  }
}
