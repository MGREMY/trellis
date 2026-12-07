import { removeHttpLoader } from './package-json';
import { createWorkspace } from './workspace.testing';

import { readJson, updateJson, type Tree } from '@nx/devkit';

const LOADER = '@ngx-translate/http-loader';

function withLoader(files: Record<string, string> = {}): Tree {
  const tree = createWorkspace(files);
  updateJson(tree, 'package.json', (json) => ({
    ...json,
    dependencies: { [LOADER]: '^17.0.0', zod: '^4.4.3' },
    devDependencies: { [LOADER]: '^17.0.0', typescript: '6.0.0' },
  }));

  return tree;
}

describe('removeHttpLoader', () => {
  it('removes it from the dependencies and the dev dependencies when nothing imports it', () => {
    const tree = withLoader({ 'apps/a/src/a.ts': "import { a } from '@mgremy/core';" });

    removeHttpLoader(tree);

    const json = readJson(tree, 'package.json');
    expect(json.dependencies).toEqual({ zod: '^4.4.3' });
    expect(json.devDependencies).toEqual({ typescript: '6.0.0' });
  });

  it.each(['apps/a/src/a.ts', 'apps/a/tools/load.mjs'])('keeps it when %s imports it', (path) => {
    const tree = withLoader({ [path]: `import { x } from '${LOADER}';` });

    removeHttpLoader(tree);

    expect(readJson(tree, 'package.json').dependencies[LOADER]).toBe('^17.0.0');
  });

  it('does not count the files git ignores', () => {
    const tree = withLoader({
      '.gitignore': 'dist\n',
      'dist/a.js': `require('${LOADER}')`,
    });

    removeHttpLoader(tree);

    expect(readJson(tree, 'package.json').dependencies[LOADER]).toBeUndefined();
  });

  it('does nothing without a package.json', () => {
    const tree = createWorkspace();
    tree.delete('package.json');

    expect(() => removeHttpLoader(tree)).not.toThrow();
  });
});
