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

  it('should name the files and the classes after the id and its singular', async () => {
    await moduleGenerator(tree, { name: 'blog-posts', app, skipFormat: true });
    const feature = joinPathFragments('libs', 'modules', 'blog-posts', 'feature', 'src');
    const page = tree.read(joinPathFragments(feature, 'pages', 'blog-post-list', 'blog-post-list.page.ts'), 'utf-8');

    expect(
      tree.exists(joinPathFragments('libs', 'modules', 'blog-posts', 'model', 'src', 'blog-post.model.ts'))
    ).toBeTruthy();
    expect(tree.read(joinPathFragments(feature, 'module.ts'), 'utf-8')).toContain(
      "export const BLOG_POSTS_MODULE: AppModule<AppRequirement> = {\n  id: 'blog-posts',"
    );
    expect(page).toContain('export default class BlogPostListPage');
    expect(JSON.parse(tree.read(joinPathFragments(feature, 'i18n', 'en-US.json'), 'utf-8') ?? '{}').nav.title).toEqual(
      'Blog posts'
    );
    expect(page).toContain("selector: 'shop-blog-post-list-page'");
    expect(tree.exists(joinPathFragments(feature, 'i18n', 'translations.spec.ts'))).toBeTruthy();
  });

  it('should take the singular given', async () => {
    await moduleGenerator(tree, { name: 'people', entity: 'person', app, skipFormat: true });

    expect(tree.exists(joinPathFragments('libs', 'modules', 'people', 'model', 'src', 'person.model.ts'))).toBeTruthy();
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
