import type { NormalizedOptions } from '../normalized-options';

import { joinPathFragments, logger, readProjectConfiguration, type Tree } from '@nx/devkit';

/** The list of the modules in the composition root: `provideAppModules({ modules: [...] })` */
const MODULES_LIST = /(provideAppModules\(\{\s*modules:\s*\[)([^\]]*)(\])/;

/**
 * Declares the module in the `app.config.ts` of the application: its import, and its descriptor at the end of the
 * list of `provideAppModules`. A file whose list is written another way is left as it is, with a warning.
 *
 * @param tree The file tree of the workspace.
 * @param options The normalized generator options.
 */
export function registerModule(tree: Tree, options: NormalizedOptions) {
  const { sourceRoot, root } = readProjectConfiguration(tree, options.app);
  const appConfig = joinPathFragments(sourceRoot ?? joinPathFragments(root, 'src'), 'app', 'app.config.ts');
  const descriptor = `${options.idConstant}_MODULE`;
  const content = tree.read(appConfig, 'utf-8');

  if (!content || !MODULES_LIST.test(content)) {
    logger.warn(
      `${appConfig}: add "import { ${descriptor} } from '@libs/${options.id}/feature';" and ${descriptor} to the modules of provideAppModules.`
    );
    return;
  }

  const withModule = content.replace(MODULES_LIST, (_, start: string, modules: string, end: string) => {
    const list = modules.trim().replace(/,$/, '');

    return `${start}${list ? `${list}, ` : ''}${descriptor}${end}`;
  });
  // Formatting sorts the imports: placing it first is enough
  tree.write(appConfig, `import { ${descriptor} } from '@libs/${options.id}/feature';\n${withModule}`);
}
