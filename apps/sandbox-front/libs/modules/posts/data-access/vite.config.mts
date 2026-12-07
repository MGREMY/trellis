/// <reference types="vitest" />
import angular from '@analogjs/vite-plugin-angular';
import tsconfigPaths from 'vite-tsconfig-paths';
import { defineConfig } from 'vitest/config';

export default defineConfig(() => ({
  root: import.meta.dirname,
  cacheDir:
    '../../../../../../node_modules/.vite/apps/sandbox-front/libs/modules/posts/data-access',
  plugins: [
    angular({ tsconfig: `${import.meta.dirname}/tsconfig.spec.json` }),
    tsconfigPaths({ root: '../../../../../..' }),
  ],
  test: {
    name: 'sandbox-posts-data-access',
    watch: false,
    globals: true,
    environment: 'jsdom',
    setupFiles: ['src/test-setup.ts'],
    include: ['src/**/*.spec.ts'],
    reporters: ['default'],
    // The sandbox is not part of Codecov: no Cobertura file, nothing written to coverage/
    coverage: {
      provider: 'v8' as const,
      reporter: ['text-summary'],
    },
  },
}));
