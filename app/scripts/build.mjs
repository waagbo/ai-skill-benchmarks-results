// Builds everything, in order. Output goes to dist/, which is not committed.
import { execFileSync } from 'node:child_process';
import { cpSync, mkdirSync, rmSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { build } from 'esbuild';

process.chdir(fileURLToPath(new URL('..', import.meta.url)));

const run = (command, ...args) => execFileSync(command, args, { stdio: 'inherit' });
const tsc = (project) => run(process.execPath, 'node_modules/typescript/bin/tsc', '-p', project);
const step = (name) => console.log(`\n== ${name}`);

rmSync('dist', { recursive: true, force: true });

step('Orders');
run(process.execPath, 'data/generate.mjs');

step('Type check');
tsc('tsconfig.json');

step('Component');
await build({
  entryPoints: ['packages/table/src/index.ts'],
  outfile: 'dist/data-table.js',
  bundle: true,
  format: 'esm',
  target: 'es2023',
  minify: true,
  charset: 'utf8',
});
tsc('tsconfig.build.json');
writeFileSync('dist/data-table.d.ts', "export * from './types/index.js';\n");

step('React package');
await build({
  entryPoints: ['packages/react/src/index.tsx'],
  outfile: 'dist/react/index.js',
  bundle: true,
  format: 'esm',
  target: 'es2023',
  charset: 'utf8',
  jsx: 'automatic',
  external: ['react', 'react/jsx-runtime'],
});
tsc('tsconfig.react.json');
writeFileSync('dist/react/index.d.ts', "export * from './types/react/src/index.js';\n");
cpSync('packages/react/package.json', 'dist/react/package.json');
// Through the npm that runs this script: on Windows "npm" is a .cmd file, which can't be started directly.
const npm = process.env.npm_execpath ? [process.execPath, process.env.npm_execpath] : ['npm'];
run(...npm, 'pack', './dist/react', '--pack-destination', 'dist', '--silent');

step('Blazor package');
cpSync('dist/data-table.js', 'dotnet/DataTable.Blazor/wwwroot/data-table.js');
run('dotnet', 'pack', 'dotnet/DataTable.Blazor', '-c', 'Release', '-o', 'dist', '--nologo', '-v', 'q');

step('Demo site');
const wwwroot = 'dotnet/DemoServer/wwwroot';
rmSync(wwwroot, { recursive: true, force: true });
mkdirSync(wwwroot, { recursive: true });
cpSync('dist/data-table.js', `${wwwroot}/data-table.js`);
cpSync('data/orders.json', `${wwwroot}/orders.json`);
cpSync('site/shared', `${wwwroot}/shared`, { recursive: true, filter: (file) => !file.endsWith('.d.ts') });
cpSync('site/demo-html', `${wwwroot}/demo/html`, { recursive: true });
cpSync('site/docs', `${wwwroot}/docs`, { recursive: true });
cpSync('site/demo-react/index.html', `${wwwroot}/demo/react/index.html`);
// The React demo uses the built package, as an application would.
await build({
  entryPoints: ['site/demo-react/main.tsx'],
  outfile: `${wwwroot}/demo/react/main.js`,
  bundle: true,
  format: 'esm',
  target: 'es2023',
  minify: true,
  charset: 'utf8',
  jsx: 'automatic',
  alias: { 'data-table-react': './dist/react/index.js' },
  define: { 'process.env.NODE_ENV': '"production"' },
});
run('dotnet', 'publish', 'dotnet/DemoServer', '-c', 'Release', '-o', 'dist/server', '--nologo', '-v', 'q');
