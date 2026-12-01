// ESLint flat config, Þróunarhandbók 6. útg., Viðaukar 15.3.1 and 15.3.2.
// Run with `npm run lint`, which uses --max-warnings 0 (warnings are errors, Viðaukar 15.4).
// Formatting is Prettier's job (`npm run format:check`); no stylistic layout rules here.
import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import importPlugin from 'eslint-plugin-import';
import jsxA11y from 'eslint-plugin-jsx-a11y';
import react from 'eslint-plugin-react';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

/** Promote every rule in a config to "error" (React-specific rules must be errors, Viðaukar 15.3.2). */
function asErrors(rules = {}) {
  return Object.fromEntries(
    Object.entries(rules).map(([name, value]) => {
      if (Array.isArray(value)) {
        return [name, value[0] === 'off' || value[0] === 0 ? value : ['error', ...value.slice(1)]];
      }
      return [name, value === 'off' || value === 0 ? value : 'error'];
    }),
  );
}

export default defineConfig([
  // Generated output and .NET build folders are not linted.
  globalIgnores(['coverage', 'node_modules', '**/bin', '**/obj', 'Clients/*/wwwroot']),

  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      js.configs.recommended,
      tseslint.configs.strictTypeChecked,
      tseslint.configs.stylisticTypeChecked,
      importPlugin.flatConfigs.recommended,
      importPlugin.flatConfigs.typescript,
    ],
    languageOptions: {
      globals: globals.browser,
      parserOptions: {
        projectService: true,
        tsconfigRootDir: import.meta.dirname,
      },
    },
    settings: {
      react: { version: 'detect' },
      'import/resolver': {
        typescript: { project: './tsconfig.json' },
      },
    },
    plugins: {
      react,
      'react-hooks': reactHooks,
      'jsx-a11y': jsxA11y,
    },
    rules: {
      ...asErrors(react.configs.flat.recommended.rules),
      ...asErrors(react.configs.flat['jsx-runtime'].rules),
      ...asErrors(reactHooks.configs.flat.recommended.rules),
      ...asErrors(jsxA11y.flatConfigs.strict.rules),

      // Layering, Þróunarhandbók 6. útg., kafli 9.5.5 and Viðaukar 16.4:
      // pages may import components and services, never the other way round.
      'import/no-restricted-paths': [
        'error',
        {
          zones: [
            {
              target: './src/components',
              from: './src/pages',
              message: 'components/ must not import pages/.',
            },
            {
              target: './src/hooks',
              from: ['./src/pages', './src/components'],
              message: 'hooks/ must not import pages/ or components/.',
            },
            {
              target: './src/api',
              from: ['./src/pages', './src/components', './src/hooks'],
              message: 'api/ (services) must not import UI code.',
            },
            {
              target: './src/types',
              from: ['./src/pages', './src/components', './src/hooks', './src/api'],
              message: 'types/ is the innermost layer.',
            },
            {
              target: './src/locales',
              from: ['./src/pages', './src/components', './src/hooks', './src/api'],
              message: 'locales/ holds strings only.',
            },
          ],
        },
      ],
      'import/no-default-export': 'error',
      'import/no-cycle': 'error',
    },
  },

  // Config files must use default exports.
  {
    files: ['vite.config.ts'],
    rules: { 'import/no-default-export': 'off' },
  },

  // This file is plain JavaScript; lint it without type information.
  {
    files: ['eslint.config.js'],
    extends: [js.configs.recommended],
    languageOptions: { globals: globals.node },
  },
]);
