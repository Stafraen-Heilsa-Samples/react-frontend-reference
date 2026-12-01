import { fileURLToPath } from 'node:url';

import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

// The hosted React UI is served from wwwroot of the ASP.NET service that also
// provides its API (Þróunarhandbók 6. útg., kafli 8.2.2.14). The MSBuild target in
// Clients/TemplateWebClient/TemplateWebClient.csproj runs `npm run build`, which
// writes here (kafli 8.2.2.10).
const outDir = 'Clients/TemplateWebClient/wwwroot';

// Source maps are written only when the MSBuild target asks for them (Debug builds).
// Release builds, and therefore `dotnet publish` and the container, ship none
// (kafli 8.2.2.10). The Vite dev server always serves source maps.
const sourcemap = process.env.FRONTEND_SOURCEMAP === 'true';

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },

  // Development only: `npm run dev` serves the UI with hot reload and forwards API
  // calls to the ASP.NET service started with `dotnet run`. Node.js never runs in production.
  server: {
    proxy: {
      '/api': {
        target: 'https://localhost:5001',
        changeOrigin: true,
        secure: false,
      },
    },
  },

  build: {
    outDir,
    emptyOutDir: true,
    sourcemap,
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
