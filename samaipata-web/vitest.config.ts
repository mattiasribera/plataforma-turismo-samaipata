import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';
import path from 'path';

export default defineConfig({
  plugins: [react()],
  test: {
    environment: 'jsdom',
    setupFiles: ['./tests/setup.tsx'],
    globals: true,
    pool: 'forks',
    include: ['tests/components/**/*.test.{ts,tsx}', 'tests/lib/**/*.test.ts'],
    exclude: ['tests/e2e/**', 'node_modules/**'],
    // Process next-intl through Vite so its bare `next/navigation` imports resolve
    // (and honour the mocks in tests/setup.tsx) instead of failing in Node's ESM loader.
    server: { deps: { inline: ['next-intl'] } },
  },
  resolve: {
    alias: {
      '@': path.resolve(__dirname, './'),
    },
  },
});
