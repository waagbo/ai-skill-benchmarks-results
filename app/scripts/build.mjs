// Builds everything: the web component, both packages and the demo site.
import { execFileSync } from 'node:child_process';
import { copyFileSync, cpSync, mkdirSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import * as esbuild from 'esbuild';

const root = dirname(dirname(fileURLToPath(import.meta.url)));
process.chdir(root);

const require = createRequire(import.meta.url);
const tsc = join(dirname(require.resolve('typescript/package.json')), 'bin', 'tsc');

function run(command, args) {
  execFileSync(command, args, { stdio: 'inherit' });
}
/** Type checks, and writes declarations or modules where the configuration asks for them. */
const compile = project => run(process.execPath, [tsc, '-p', project]);
const step = text => console.log(`\n▸ ${text}`);

const bundle = options => esbuild.build({ bundle: true, format: 'esm', target: 'es2022', logLevel: 'warning', ...options });

const element = 'packages/data-table';
const react = 'packages/react';
const blazor = 'blazor/DataTable.Blazor';
const site = 'demo/DemoSite';

for (const path of ['artifacts', `${element}/dist`, `${react}/dist`]) rmSync(path, { recursive: true, force: true });
mkdirSync('artifacts');

step('Data');
run(process.execPath, ['data/generate.mjs']);

step('Web component');
compile(`${element}/tsconfig.json`);
const component = `${element}/dist/data-table.js`;
await bundle({ entryPoints: [`${element}/dist/esm/index.js`], outfile: component, minify: true });

step('React package');
compile(`${react}/tsconfig.json`);
// The package contains the web component and its types, so that React is all it needs.
await bundle({ entryPoints: [`${react}/src/index.ts`], outfile: `${react}/dist/index.js`, external: ['react'] });
mkdirSync(`${react}/dist/element`);
for (const file of readdirSync(`${element}/dist/esm`).filter(name => name.endsWith('.d.ts'))) {
  copyFileSync(`${element}/dist/esm/${file}`, `${react}/dist/element/${file}`);
}
const declarations = `${react}/dist/index.d.ts`;
writeFileSync(declarations, readFileSync(declarations, 'utf8').replaceAll("'data-table-element'", "'./element/index.js'"));
run('npm', ['pack', '--workspace', 'data-table-react', '--pack-destination', 'artifacts', '--silent']);

step('Blazor package');
compile(`${blazor}/Interop/tsconfig.json`);
// Holds only built files, so a fresh checkout does not have it.
mkdirSync(`${blazor}/wwwroot`, { recursive: true });
copyFileSync(component, `${blazor}/wwwroot/data-table.js`);
await esbuild.build({
  entryPoints: [`${blazor}/Interop/data-table-blazor.ts`],
  outfile: `${blazor}/wwwroot/data-table-blazor.js`,
  format: 'esm',
  target: 'es2022',
  logLevel: 'warning',
});
run('dotnet', ['pack', blazor, '--configuration', 'Release', '--output', 'artifacts', '--nologo']);

step('Demo site');
compile('demo/react/tsconfig.json');
await bundle({
  entryPoints: ['demo/react/main.tsx'],
  outfile: `${site}/wwwroot/demo/react/app.js`,
  jsx: 'automatic',
  minify: true,
  define: { 'process.env.NODE_ENV': '"production"' },
});
copyFileSync(component, `${site}/wwwroot/data-table.js`);
mkdirSync(`${site}/wwwroot/data`, { recursive: true });
cpSync('data/orders.json', `${site}/wwwroot/data/orders.json`);
run('dotnet', ['publish', site, '--configuration', 'Release', '--output', 'artifacts/site', '--nologo']);

console.log('\nBuilt. Start the demo site with: npm start');
