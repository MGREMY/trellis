import { defineConfig } from 'vitest/config';

export default defineConfig(() => ({
  root: import.meta.dirname,
  cacheDir: '../../node_modules/.vite/tools/trellis-plugin',
  test: {
    name: 'trellis-plugin',
    watch: false,
    globals: true,
    environment: 'node',
    include: ['src/**/*.spec.ts'],
    reporters: ['default'],
    // Workspace tooling, not published: not part of Codecov, nothing written to coverage/
    coverage: {
      provider: 'v8' as const,
      reporter: ['text-summary'],
    },
  },
}));
