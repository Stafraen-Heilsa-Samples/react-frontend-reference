import { fileURLToPath } from 'node:url';

import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },

  server: {
    proxy: {
      '/api': {
        target: 'https://localhost:5001',
        changeOrigin: true,
        secure: false,
      },
    },
  },

  // Source maps are produced by the dev server only; production builds ship none
  // (Þróunarhandbók 6. útg., kafli 8.2.2.10).
  build: {
    sourcemap: false,
  },

  assetsInclude: ['**/*.svg', '**/*.csv'],

  // Unit tests: Vitest + React Testing Library (Þróunarhandbók 6. útg., kafli 8.2.2.8).
  // They run in CI/CD only, never in production.
  test: {
    environment: 'jsdom',
    include: ['Tests/UnitTests/**/*.test.{ts,tsx}'],
    setupFiles: ['Tests/UnitTests/setup.ts'],
    coverage: {
      provider: 'v8',
      include: ['src/**/*.{ts,tsx}'],
      exclude: [
        // Justification: generated shadcn/ui components (lower-case file names) are
        // thin wrappers over Radix UI primitives with no custom logic
        // (Þróunarhandbók 6. útg., kafli 13.2.2; Viðaukar 11.1.1).
        'src/components/Sameiginlegt/[a-z]*.{ts,tsx}',
        // Justification: type declarations only, no executable code.
        'src/**/*.d.ts',
      ],
      reporter: ['text', 'lcov'],
      // Local floor matching the total-coverage minimum in kafli 13.2.1 (>= 65%).
      // The >= 80% new-code rule is enforced by the buyer's SonarCloud quality gate.
      thresholds: {
        lines: 65,
        statements: 65,
        functions: 65,
        branches: 65,
      },
    },
  },
});
