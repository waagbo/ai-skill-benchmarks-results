// Builds everything: the web component, the React package, the Blazor package and the demo site.
import { execFileSync } from 'node:child_process';
import { cpSync, mkdirSync, rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import * as esbuild from 'esbuild';

const root = fileURLToPath(new URL('..', import.meta.url));
const node = (...args) => execFileSync(process.execPath, args, { cwd: root, stdio: 'inherit' });
const dotnet = (...args) => execFileSync('dotnet', args, { cwd: root, stdio: 'inherit' });
const tsc = (project) => node('node_modules/typescript/bin/tsc', '-p', project);
const path = (file) => `${root}${file}`;
const copy = (from, to) => cpSync(path(from), path(to), { recursive: true });
const step = (name) => console.log(`\n== ${name}`);

const site = 'demo/Server/wwwroot';

// Old output must not end up in a package or on the site.
for (const folder of ['dist', site, 'packages/data-table/dist', 'packages/data-table-react/dist']) {
  rmSync(path(folder), { recursive: true, force: true });
}

step('Orders');
node('data/generate.mjs');

step('Web component');
tsc('packages/data-table');
await esbuild.build({
  entryPoints: [path('packages/data-table/src/index.ts')],
  outfile: path('packages/data-table/dist/data-table.js'),
  bundle: true,
  format: 'esm',
  target: 'es2022',
  minify: true,
});

step('React package');
tsc('packages/data-table-react');
mkdirSync(path('dist/packages'), { recursive: true });
// npm tells its scripts where it is. That works on every system, unlike the name `npm`.
node(process.env.npm_execpath, 'pack', '--workspace', 'data-table-react', '--pack-destination', 'dist/packages');

step('Blazor package');
copy('packages/data-table/dist/data-table.js', 'blazor/DataTable.Blazor/wwwroot/data-table.js');
dotnet('pack', 'blazor/DataTable.Blazor', '-c', 'Release', '-o', 'dist/packages');

step('Demo site');
mkdirSync(path(`${site}/data`), { recursive: true });
copy('demo/web/docs', site);
copy('demo/web/shared', `${site}/shared`);
copy('demo/web/html', `${site}/demo/html`);
copy('demo/web/react/index.html', `${site}/demo/react/index.html`);
copy('packages/data-table/dist/data-table.js', `${site}/data-table.js`);
copy('data/orders.json', `${site}/data/orders.json`);
tsc('demo/web');
await esbuild.build({
  entryPoints: [path('demo/web/react/main.tsx')],
  outfile: path(`${site}/demo/react/bundle.js`),
  bundle: true,
  format: 'esm',
  target: 'es2022',
  jsx: 'automatic',
  minify: true,
  define: { 'process.env.NODE_ENV': '"production"' },
});
dotnet('publish', 'demo/Server', '-c', 'Release', '-o', 'dist/site');

console.log('\nBuilt. Start the demo site with: npm start');
