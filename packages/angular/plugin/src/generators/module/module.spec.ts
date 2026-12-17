import { appGenerator } from '../app/app';
import { moduleGenerator } from './module';

import { joinPathFragments, readProjectConfiguration, type Tree } from '@nx/devkit';
import { createTreeWithEmptyWorkspace } from '@nx/devkit/testing';

describe('module generator', () => {
  const app = 'shop';
  let tree: Tree;

  beforeEach(async () => {
    tree = createTreeWithEmptyWorkspace({ layout: 'apps-libs' });
    await appGenerator(tree, { name: app, prefix: 'shop', skipFormat: true });
  });

  it('should create the model, data-access and feature libraries of the module', async () => {
    await moduleGenerator(tree, { name: 'blog-posts', app, skipFormat: true });
    const tsconfig = JSON.parse(tree.read('tsconfig.base.json', 'utf-8') ?? '{}');

    for (const part of ['model', 'data-access', 'feature']) {
      const project = readProjectConfiguration(tree, `blog-posts-${part}`);

      expect(project.root).toEqual(joinPathFragments('libs', 'modules', 'blog-posts', part));
      expect(project.tags).toEqual([part === 'model' ? 'module-model' : 'module']);
      expect(tsconfig.compilerOptions.paths[`@libs/blog-posts/${part}`]).toBeDefined();
    }
  });

  it('should name the files, the classes and the permissions after the id', async () => {
    await moduleGenerator(tree, { name: 'blog-posts', app, skipFormat: true });
    const module = joinPathFragments('libs', 'modules', 'blog-posts');
    const permissions = tree.read(joinPathFragments(module, 'model', 'src', 'blog-posts.permissions.ts'), 'utf-8');
    const descriptor = tree.read(joinPathFragments(module, 'feature', 'src', 'module.ts'), 'utf-8');

    expect(permissions).toContain('export const BlogPostsPermissions = {');
    expect(permissions).toContain("Read: 'blog-posts:read'");
    expect(permissions).toContain("Write: 'blog-posts:write'");
    expect(descriptor).toContain(
      "export const BLOG_POSTS_MODULE: AppModule<AppRequirement> = {\n  id: 'blog-posts',\n  requirement: { permissions: BlogPostsPermissions.Read },"
    );
  });

  it('should generate an empty module', async () => {
    await moduleGenerator(tree, { name: 'blog-posts', app, skipFormat: true });
    const module = joinPathFragments('libs', 'modules', 'blog-posts');
    const feature = joinPathFragments(module, 'feature', 'src');
    // The setup of the tests comes from Nx
    const filesOf = (folder: string) =>
      tree
        .children(folder)
        .filter((file) => file !== 'test-setup.ts')
        .sort();

    expect(filesOf(joinPathFragments(module, 'model', 'src'))).toEqual(['blog-posts.permissions.ts', 'index.ts']);
    expect(filesOf(joinPathFragments(module, 'data-access', 'src'))).toEqual(['index.ts']);
    expect(filesOf(feature)).toEqual(['blog-posts.routes.ts', 'i18n', 'index.ts', 'module.ts']);
    expect(filesOf(joinPathFragments(feature, 'i18n'))).toEqual(['en-US.json', 'fr-FR.json', 'translations.spec.ts']);
    expect(tree.read(joinPathFragments(feature, 'blog-posts.routes.ts'), 'utf-8')).toContain(
      'const routes: Routes = [];'
    );
    for (const language of ['en-US', 'fr-FR']) {
      expect(JSON.parse(tree.read(joinPathFragments(feature, 'i18n', `${language}.json`), 'utf-8') ?? '')).toEqual({});
    }
  });

  it('should declare the module in the application', async () => {
    await moduleGenerator(tree, { name: 'blog-posts', app, skipFormat: true });
    const config = tree.read(joinPathFragments('apps', app, 'src', 'app', 'app.config.ts'), 'utf-8');

    expect(config).toContain("import { BLOG_POSTS_MODULE } from '@libs/blog-posts/feature';");
    expect(config).toContain('modules: [USERS_MODULE, ROLES_MODULE, NOTIFICATIONS_MODULE, BLOG_POSTS_MODULE]');
  });

  it('should refuse a module that already exists', async () => {
    await expect(moduleGenerator(tree, { name: 'users', app, skipFormat: true })).rejects.toThrow('already exists');
  });

  it('should refuse an id that the back would refuse', async () => {
    await expect(moduleGenerator(tree, { name: '1blogs', app, skipFormat: true })).rejects.toThrow('not valid');
  });
});
