import jsdoc from 'eslint-plugin-jsdoc';

// Libraries only: the documentation site reads the JSDoc of every public API, so a missing comment
// is an error. Private and protected members, constructors, specs and their helpers (`testing.ts`)
// are not documented.
export default [
  {
    files: ['**/*.ts'],
    ignores: ['**/*.spec.ts', '**/test-setup.ts', '**/testing.ts', '**/files/**'],
    plugins: { jsdoc },
    rules: {
      'jsdoc/require-jsdoc': [
        'error',
        {
          publicOnly: true,
          checkConstructors: false,
          require: {
            FunctionDeclaration: true,
            ClassDeclaration: true,
            MethodDefinition: false,
            ArrowFunctionExpression: true,
            FunctionExpression: true,
          },
          contexts: [
            'TSInterfaceDeclaration',
            'TSTypeAliasDeclaration',
            'TSEnumDeclaration',
            'ExportNamedDeclaration > VariableDeclaration',
            // Methods, except those prefixed `_` (private by convention)
            'MethodDefinition[key.name=/^[^_]/]',
          ],
        },
      ],
    },
  },
];
