import { viteStaticCopy } from 'vite-plugin-static-copy';
import tsconfigPaths from 'vite-tsconfig-paths';
import { defineConfig } from 'vitest/config';

export default defineConfig(() => ({
  root: import.meta.dirname,
  cacheDir: '../../../node_modules/.vite/packages/angular/plugin',
  plugins: [
    tsconfigPaths(),
    viteStaticCopy({
      targets: [{ src: '*.md', dest: '.' }],
    }),
  ],
  test: {
    name: 'plugin',
    watch: false,
    // The app generator runs the Angular application generator: a few seconds, up to 30 in the CI
    testTimeout: 120_000,
    hookTimeout: 120_000,
    globals: true,
    environment: 'jsdom',
    include: ['{src,tests}/**/*.{test,spec}.{js,mjs,cjs,ts,mts,cts,jsx,tsx}'],
    reporters: ['default'],
    coverage: {
      reportsDirectory: '../../../coverage/packages/angular/plugin',
      provider: 'v8' as const,
      // Cobertura: uploaded to Codecov by the CI
      reporter: ['text-summary', 'html', 'cobertura'],
      // Every source file, tested or not (secondary entry points included)
      include: ['**/src/**/*.ts'],
      exclude: ['**/*.spec.ts', '**/test-setup.ts', '**/index.ts'],
    },
  },
}));
