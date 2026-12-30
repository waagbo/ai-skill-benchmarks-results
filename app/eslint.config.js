import js from '@eslint/js';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export default tseslint.config(
  // Build output and copied files.
  {
    ignores: [
      'dist/',
      '**/node_modules/',
      '**/bin/',
      '**/obj/',
      'data/',
      'dotnet/DemoServer/wwwroot/',
      'dotnet/DataTable.Blazor/wwwroot/data-table.js',
    ],
  },
  js.configs.recommended,
  tseslint.configs.strict,
  { languageOptions: { globals: { ...globals.browser, ...globals.node } } },
);
