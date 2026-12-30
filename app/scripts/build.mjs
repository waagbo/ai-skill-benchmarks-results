// Builds everything: the data, both npm packages, the NuGet package and the demo site.
import { execFileSync } from 'node:child_process';
import { copyFileSync, rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { build } from 'esbuild';

process.chdir(fileURLToPath(new URL('..', import.meta.url)));

/** Runs npm the way this script was started, which also works on Windows. */
function npm(...args) {
  run(process.execPath, [process.env.npm_execpath, ...args]);
}

function run(command, args) {
  execFileSync(command, args, { stdio: 'inherit' });
}

function step(title) {
  console.log(`\n=== ${title} ===`);
}

rmSync('artifacts', { recursive: true, force: true });

step('Data');
run(process.execPath, ['data/generate.mjs']);

step('Web component and React package');
for (const name of ['packages/data-table', 'packages/data-table-react']) {
  rmSync(`${name}/dist`, { recursive: true, force: true });
}
npm('run', 'build', '--workspace', 'data-table-element');
npm('run', 'build', '--workspace', 'data-table-react');
copyFileSync('packages/data-table/dist/data-table.js', 'blazor/DataTable.Blazor/wwwroot/data-table.js');
copyFileSync('packages/data-table/dist/data-table.js', 'demo/site/wwwroot/data-table.js');

step('React demo');
npm('exec', '--', 'tsc', '-p', 'demo/react/tsconfig.json');
await build({
  entryPoints: ['demo/react/src/main.tsx'],
  outfile: 'demo/site/wwwroot/demo/react/main.js',
  bundle: true,
  format: 'esm',
  target: 'es2022',
  jsx: 'automatic',
  minify: true,
  define: { 'process.env.NODE_ENV': '"production"' },
  logLevel: 'info',
});

step('Demo site, with the Blazor demo');
run('dotnet', ['publish', 'demo/site/DemoSite.csproj', '-c', 'Release', '-o', 'artifacts/site', '--nologo']);

step('Packages');
run('dotnet', ['pack', 'blazor/DataTable.Blazor/DataTable.Blazor.csproj', '-c', 'Release', '-o', 'artifacts/packages', '--nologo']);
npm('pack', '--workspace', 'data-table-element', '--workspace', 'data-table-react', '--pack-destination', 'artifacts/packages');

console.log('\nDone. The packages are in artifacts/packages. "npm start" starts the demo site.');
