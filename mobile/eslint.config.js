// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

const { defineConfig, globalIgnores } = require('eslint/config')
const expoConfig = require('eslint-config-expo/flat')
const prettierConfig = require('eslint-config-prettier')
const reactHooks = require('eslint-plugin-react-hooks')
const reactNative = require('eslint-plugin-react-native')
const globals = require('globals')
const tseslint = require('typescript-eslint')

module.exports = defineConfig([
  globalIgnores(['.expo', 'android', 'ios', 'dist', 'node_modules', 'src/**/api/generated', 'expo-env.d.ts']),
  // Expo baseline: React, import resolution, Expo-specific rules.
  expoConfig,
  {
    files: ['**/*.{ts,tsx,mts}'],
    extends: [tseslint.configs.recommendedTypeChecked, reactHooks.configs.flat.recommended],
    plugins: {
      'react-native': reactNative,
    },
    languageOptions: {
      parserOptions: {
        projectService: true,
        tsconfigRootDir: __dirname,
      },
    },
    rules: {
      // Same rules as web-admin/eslint.config.js.
      '@typescript-eslint/consistent-type-imports': ['error', { fixStyle: 'inline-type-imports' }],
      '@typescript-eslint/no-unused-vars': ['error', { argsIgnorePattern: '^_', varsIgnorePattern: '^_' }],
      '@typescript-eslint/no-floating-promises': 'error',
      '@typescript-eslint/no-misused-promises': ['error', { checksVoidReturn: { attributes: false } }],
      eqeqeq: ['error', 'always'],
      'no-console': ['warn', { allow: ['warn', 'error'] }],
      // Flags idiomatic default-instance calls such as axios.create and i18n.use.
      'import/no-named-as-default-member': 'off',

      // React Native specifics.
      'react-native/no-unused-styles': 'error',
      'react-native/no-inline-styles': 'warn',
      'react-native/no-single-element-style-arrays': 'warn',
      'react-native/split-platform-components': 'error',
      // Colours come from the Paper theme – raw literals in components bypass light/dark mode.
      'react-native/no-color-literals': 'warn',
    },
  },
  {
    // The theme is where colour literals belong.
    files: ['src/shared/theme/**'],
    rules: {
      'react-native/no-color-literals': 'off',
    },
  },
  {
    // Node-side tooling: Orval config and its helpers (ESM), the end-to-end build script, plus the Expo app config.
    files: ['orval.config.mts', 'orval/**/*.ts', 'e2e/**/*.ts', 'app.config.ts'],
    languageOptions: {
      globals: globals.node,
    },
    rules: {
      // Build-time scripts report progress to the terminal.
      'no-console': 'off',
    },
  },
  {
    // Orval files and the end-to-end scripts are type-checked by tsconfig.node.json (Node ESM, .ts imports), not the
    // app tsconfig.
    files: ['orval.config.mts', 'orval/**/*.ts', 'e2e/**/*.ts'],
    languageOptions: {
      parserOptions: {
        projectService: false,
        project: './tsconfig.node.json',
        tsconfigRootDir: __dirname,
      },
    },
  },
  {
    files: ['**/*.js'],
    extends: [tseslint.configs.disableTypeChecked],
    languageOptions: {
      globals: globals.node,
    },
  },
  // Last – turns off every stylistic rule Prettier owns.
  prettierConfig,
])
