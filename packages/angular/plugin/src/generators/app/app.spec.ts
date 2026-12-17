import { appGenerator } from './app';
import { AppGeneratorSchema } from './schema';

import { joinPathFragments, readProjectConfiguration, type Tree } from '@nx/devkit';
import { createTreeWithEmptyWorkspace } from '@nx/devkit/testing';

describe('app generator', () => {
  describe('required and optional parameters', () => {
    let tree: Tree;
    const appName = 'appName';

    beforeEach(async () => {
      tree = createTreeWithEmptyWorkspace({
        layout: 'apps-libs',
      });
    });

    it('should run successfully with required parameters', async () => {
      await appGenerator(tree, {
        name: appName,
        skipFormat: true,
      });

      const config = readProjectConfiguration(tree, appName);

      expect(config).toBeDefined();
    });

    it('should run successfully with prefix parameter', async () => {
      await appGenerator(tree, {
        name: appName,
        prefix: 'app',
        skipFormat: true,
      });

      const config = readProjectConfiguration(tree, appName);

      expect(config).toBeDefined();
    });

    it('should run successfully with tags parameter', async () => {
      await appGenerator(tree, {
        name: appName,
        tags: 'some random tags',
        skipFormat: true,
      });

      const config = readProjectConfiguration(tree, appName);

      expect(config).toBeDefined();
    });

    it('should run successfully with all parameters', async () => {
      await appGenerator(tree, {
        name: appName,
        prefix: 'app',
        tags: 'some random tags',
        skipFormat: true,
      });

      const config = readProjectConfiguration(tree, appName);

      expect(config).toBeDefined();
    });
  });

  describe('application configuration', () => {
    let tree: Tree;
    const options: AppGeneratorSchema = {
      name: 'myTestApp',
      prefix: 'app',
      tags: 'some random tags',
      skipFormat: true,
    };

    // Generated once, a generation takes several seconds: a test that writes in the tree creates its own
    beforeAll(async () => {
      tree = createTreeWithEmptyWorkspace({
        layout: 'apps-libs',
      });

      await appGenerator(tree, options);
    });

    it('should create angular application', async () => {
      const config = readProjectConfiguration(tree, options.name);

      expect(config).toBeDefined();

      expect(config.name).toEqual(options.name);
      expect(config.tags).toEqual([options.tags]);
      expect(config.projectType).toEqual('application');
      expect(config.root).toEqual(joinPathFragments('apps', options.name));
    });

    it('should create docker configuration', async () => {
      expect(tree.exists(joinPathFragments('docker', options.name))).toBeTruthy();

      const dockerFolderChildren = tree.children(joinPathFragments('docker', options.name));

      expect(dockerFolderChildren).toContain('Dockerfile');
      expect(dockerFolderChildren).toContain('nginx.conf');
      expect(dockerFolderChildren).toContain('runtime-config.sh');
      expect(dockerFolderChildren).toContain('security-headers.conf');
      expect(tree.read(joinPathFragments('docker', options.name, 'Dockerfile'), 'utf-8')).toContain(
        `/app/dist/apps/${options.name}/browser/`
      );
    });

    it('should update application files', async () => {
      const applicationFolderPath = joinPathFragments('apps', options.name);
      const publicFolderPath = joinPathFragments(applicationFolderPath, 'public');
      const srcFolderPath = joinPathFragments(applicationFolderPath, 'src');

      expect(tree.exists(joinPathFragments(applicationFolderPath, 'eslint.config.mjs'))).toBeTruthy();
      expect(tree.exists(joinPathFragments(applicationFolderPath, 'postcss.config.json'))).toBeTruthy();

      expect(tree.children(joinPathFragments(publicFolderPath, 'assets'))).toContain('config.json');
      expect(tree.children(joinPathFragments(publicFolderPath, 'i18n'))).toContain('en-US.json');
      expect(tree.children(joinPathFragments(publicFolderPath, 'i18n'))).toContain('fr-FR.json');

      expect(tree.exists(joinPathFragments(srcFolderPath, 'styles', 'styles.css'))).toBeTruthy();
      expect(tree.exists(joinPathFragments(srcFolderPath, 'fonts', 'roboto.ttf'))).toBeTruthy();
      expect(tree.exists(joinPathFragments(srcFolderPath, 'styles.css'))).toBeFalsy();
      expect(tree.exists(joinPathFragments(srcFolderPath, 'app', 'nx-welcome.ts'))).toBeFalsy();
      expect(tree.exists(joinPathFragments(srcFolderPath, 'app', 'app.html'))).toBeFalsy();
      expect(tree.read(joinPathFragments(srcFolderPath, 'app', 'app.ts'), 'utf-8')).toContain('RouterOutlet');

      expect(tree.read(joinPathFragments(srcFolderPath, 'main.ts'), 'utf-8')).toContain('loadConfig');
      expect(tree.read(joinPathFragments(srcFolderPath, 'app', 'app.config.ts'), 'utf-8')).toContain(
        'providePlatform()'
      );
      expect(
        JSON.parse(tree.read(joinPathFragments(publicFolderPath, 'assets', 'config.json'), 'utf-8') ?? '{}')
      ).toEqual({
        apiUrl: '${APP_API_URL}',
        defaultLanguage: '${APP_DEFAULT_LANGUAGE}',
      });
      expect(tree.exists(joinPathFragments(srcFolderPath, 'app', 'app.config'))).toBeFalsy();
      expect(tree.exists(joinPathFragments(srcFolderPath, 'app', 'app.config.ts'))).toBeTruthy();
      expect(tree.exists(joinPathFragments(srcFolderPath, 'environments'))).toBeFalsy();
    });

    it('should create the platform library, which reads the environments', async () => {
      const platform = readProjectConfiguration(tree, 'platform');
      const environments = joinPathFragments('libs', 'platform', 'src', 'environments');

      expect(platform.root).toEqual(joinPathFragments('libs', 'platform'));
      expect(platform.tags).toEqual(['platform']);
      expect(tree.read(joinPathFragments('libs', 'platform', 'src', 'lib', 'auth.ts'), 'utf-8')).toContain(
        '/roles/me/permissions'
      );
      expect(tree.exists(joinPathFragments('libs', 'platform', 'README.md'))).toBeFalsy();
      expect(tree.read(joinPathFragments(environments, 'environment.ts'), 'utf-8')).not.toContain('import');
      expect(
        readProjectConfiguration(tree, options.name).targets?.['build']?.configurations?.['production']?.[
          'fileReplacements'
        ]
      ).toEqual([
        {
          replace: joinPathFragments(environments, 'environment.ts'),
          with: joinPathFragments(environments, 'environment.production.ts'),
        },
      ]);
      expect(
        JSON.parse(tree.read('tsconfig.base.json', 'utf-8') ?? '{}').compilerOptions.paths['@libs/platform']
      ).toEqual(['./libs/platform/src/index.ts']);
    });

    it('should create the shell library, around every page of the application', async () => {
      const shell = readProjectConfiguration(tree, 'shell');
      const routes = tree.read(joinPathFragments('apps', options.name, 'src', 'app', 'app.routes.ts'), 'utf-8');

      expect(shell.root).toEqual(joinPathFragments('libs', 'shell'));
      expect(shell.tags).toEqual(['shell']);
      expect(
        tree.read(
          joinPathFragments('libs', 'shell', 'src', 'lib', 'layout', 'shell-layout', 'shell-layout.html'),
          'utf-8'
        )
      ).toContain('slotOutlet');
      expect(routes).toContain('ShellLayout');
      expect(routes).toContain('moduleRoutes()');
      expect(tree.read(joinPathFragments('apps', options.name, 'src', 'app', 'app.config.ts'), 'utf-8')).toContain(
        'provideShell()'
      );
    });

    it.each(['users', 'roles', 'notifications'])(
      'should create the native module %s, split into model, data-access and feature',
      async (id) => {
        const tsconfig = JSON.parse(tree.read('tsconfig.base.json', 'utf-8') ?? '{}');

        for (const part of ['model', 'data-access', 'feature']) {
          const project = readProjectConfiguration(tree, `${id}-${part}`);

          expect(project.root).toEqual(joinPathFragments('libs', 'modules', id, part));
          expect(project.tags).toEqual([part === 'model' ? 'module-model' : 'module']);
          expect(tsconfig.compilerOptions.paths[`@libs/${id}/${part}`]).toEqual([
            `./${joinPathFragments('libs', 'modules', id, part, 'src', 'index.ts')}`,
          ]);
        }
        expect(tree.read(joinPathFragments('libs', 'modules', id, 'feature', 'src', 'module.ts'), 'utf-8')).toContain(
          `id: '${id}'`
        );
      }
    );

    it('should test the translations of the libraries, and let the others run without test', async () => {
      const model = tree.read(joinPathFragments('libs', 'modules', 'users', 'model', 'vite.config.mts'), 'utf-8');

      for (const directory of ['platform', 'shell', 'modules/users/feature', 'modules/roles/feature']) {
        expect(tree.exists(joinPathFragments('libs', directory, 'src', 'i18n', 'translations.spec.ts'))).toBeTruthy();
      }
      expect(tree.exists(joinPathFragments('libs', 'modules', 'users', 'model', 'src', 'i18n'))).toBeFalsy();
      expect(model).toContain('passWithNoTests: true');
    });

    it('should register the native modules, the notifications in the top bar of the shell', async () => {
      const config = tree.read(joinPathFragments('apps', options.name, 'src', 'app', 'app.config.ts'), 'utf-8');
      const notifications = tree.read(
        joinPathFragments('libs', 'modules', 'notifications', 'feature', 'src', 'module.ts'),
        'utf-8'
      );
      const packageJson = JSON.parse(tree.read('package.json', 'utf-8') ?? '{}');

      expect(config).toContain('modules: [USERS_MODULE, ROLES_MODULE, NOTIFICATIONS_MODULE]');
      expect(notifications).toContain('contribute(SHELL_TOOLBAR');
      expect(packageJson.dependencies['@microsoft/signalr']).toBeDefined();
    });

    it('should not regenerate the platform library of another application', async () => {
      const tree = createTreeWithEmptyWorkspace({ layout: 'apps-libs' });
      await appGenerator(tree, options);
      tree.write(joinPathFragments('libs', 'platform', 'src', 'lib', 'auth.ts'), 'changed');

      await appGenerator(tree, { ...options, name: 'other' });

      expect(tree.read(joinPathFragments('libs', 'platform', 'src', 'lib', 'auth.ts'), 'utf-8')).toEqual('changed');
    });

    it('should serve the application under /app/, with inferred lint', async () => {
      const config = readProjectConfiguration(tree, options.name);

      expect(config.targets?.['build']?.options?.baseHref).toEqual('/app/');
      expect(config.targets?.['serve']?.options?.servePath).toEqual('/app/');
      expect(config.targets?.['lint']).toBeUndefined();
    });

    it('should configure the tests, the budget and the index', async () => {
      const config = readProjectConfiguration(tree, options.name);
      const appDir = joinPathFragments('apps', options.name);

      expect(config.targets?.['test']?.options?.buildTarget).toEqual(`${options.name}:build:development`);
      expect(
        config.targets?.['build']?.configurations?.['production']?.budgets?.find(
          (budget: { type: string }) => budget.type === 'initial'
        )?.maximumWarning
      ).toEqual('1024kb');
      expect(
        JSON.parse(tree.read(joinPathFragments(appDir, 'tsconfig.json'), 'utf-8') ?? '{}').angularCompilerOptions
      ).toMatchObject({ typeCheckHostBindings: true });
      expect(tree.read(joinPathFragments(appDir, 'src', 'index.html'), 'utf-8')).toContain('<html lang="en-US">');
    });

    it('should add the coverage provider matching vitest', async () => {
      const packageJson = JSON.parse(tree.read('package.json', 'utf-8') ?? '{}');

      expect(packageJson.devDependencies.vitest).toBeDefined();
      expect(packageJson.devDependencies['@vitest/coverage-v8']).toEqual(packageJson.devDependencies.vitest);
    });

    it('should not depend on a translation loader package', async () => {
      const packageJson = JSON.parse(tree.read('package.json', 'utf-8') ?? '{}');

      expect(packageJson.dependencies['@ngx-translate/core']).toBeDefined();
      expect(Object.keys(packageJson.dependencies).some((name) => name.endsWith('-loader'))).toBeFalsy();
    });

    it('should add the application path alias', async () => {
      const tsconfig = JSON.parse(tree.read('tsconfig.base.json', 'utf-8') ?? '{}');

      expect(tsconfig.compilerOptions.emitDecoratorMetadata).toBeUndefined();
      expect(tsconfig.compilerOptions.lib).toEqual(['dom', 'es2023']);
      expect(tsconfig.compilerOptions.paths[`@${options.name}/*`]).toEqual([
        `./${joinPathFragments('apps', options.name, 'src', 'app', '*')}`,
      ]);
    });

    it('should not create an e2e project', async () => {
      expect(tree.exists(joinPathFragments('apps', `${options.name}-e2e`))).toBeFalsy();
    });

    it('should tag the application as app by default', async () => {
      const tree = createTreeWithEmptyWorkspace({ layout: 'apps-libs' });
      await appGenerator(tree, { name: 'other', skipFormat: true });

      expect(readProjectConfiguration(tree, 'other').tags).toEqual(['app']);
    });

    it('should add the docker image workflow when the workspace uses GitHub Actions', async () => {
      const tree = createTreeWithEmptyWorkspace({ layout: 'apps-libs' });
      tree.write('.github/workflows/pull_request.yml', '');
      await appGenerator(tree, { name: 'other', skipFormat: true });

      expect(tree.exists('.github/workflows/other-docker-image.yml')).toBeTruthy();
    });
  });
});
