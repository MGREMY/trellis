/** @type {import('dependency-cruiser').IConfiguration} */
export default {
  forbidden: [
    {
      name: 'no-circular',
      severity: 'error',
      from: {},
      to: { circular: true },
    },
    {
      name: 'no-packages-to-apps',
      comment:
        'Published packages and tools are app-agnostic: they never import from an application',
      severity: 'error',
      from: { path: '^(packages|tools)/' },
      to: { path: '^apps/' },
    },
    {
      name: 'no-deep-import-between-entry-points',
      comment:
        'A secondary entry point (e.g. ng-primitives/button) only uses another one through its public API ' +
        '(@mgremy/<package>/<entry-point>), never through its src/lib internals',
      severity: 'error',
      from: { path: '^packages/angular/([^/]+)/([^/]+)/' },
      to: { path: '^packages/angular/$1/[^/]+/src/lib/', pathNot: '^packages/angular/$1/$2/' },
    },
    {
      name: 'no-app-deep-import-into-packages',
      comment:
        'Applications use the packages through their public API (@mgremy/...), never their internals',
      severity: 'error',
      from: { path: '^apps/' },
      to: { path: ['^packages/angular/[^/]+/src/lib/', '^packages/angular/[^/]+/[^/]+/src/lib/'] },
    },
    {
      name: 'no-sandbox-module-to-module-internals',
      comment: 'A module of the sandbox only uses the model of another module',
      severity: 'error',
      from: { path: '^apps/sandbox-front/libs/modules/([^/]+)/' },
      to: {
        path: '^apps/sandbox-front/libs/modules/',
        pathNot: ['^apps/sandbox-front/libs/modules/$1/', '/model/src/index\\.ts$'],
      },
    },
  ],
  options: {
    doNotFollow: { path: 'node_modules' },
    exclude: { path: '(^|/)(dist|tmp|node_modules)/' },
    tsPreCompilationDeps: true,
    tsConfig: { fileName: 'tsconfig.base.json' },
    enhancedResolveOptions: {
      exportsFields: ['exports'],
      conditionNames: ['import', 'require', 'node', 'default', 'types'],
    },
  },
};
