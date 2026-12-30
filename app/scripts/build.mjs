// Builds everything: the orders, the web component, both packages and the demo site.
import { execSync } from 'node:child_process';
import { cpSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { build } from 'esbuild';

process.chdir(fileURLToPath(new URL('..', import.meta.url)));
const env = { ...process.env, DOTNET_NOLOGO: '1', DOTNET_CLI_TELEMETRY_OPTOUT: '1' };
const run = (command) => execSync(command, { stdio: 'inherit', env });

// Both packages have the version of the React package.
const { version } = JSON.parse(readFileSync('packages/react/package.json', 'utf8'));

const site = 'demo/server/wwwroot';
const blazor = 'packages/blazor/DataTable.Blazor';
for (const path of [site, 'artifacts', 'packages/react/dist']) rmSync(path, { recursive: true, force: true });

run('node data/generate.mjs');

// The React package comes first: the type check of the demo reads its types.
run('tsc -p packages/react/tsconfig.json');
run('tsc -p tsconfig.json');

const bundle = { bundle: true, format: 'esm', target: 'es2022', logLevel: 'warning' };
await build({ ...bundle, entryPoints: ['packages/element/src/index.ts'], outfile: `${site}/data-table.js` });
cpSync(`${site}/data-table.js`, `${blazor}/wwwroot/data-table.js`);
await build({
  ...bundle,
  entryPoints: ['demo/web/react/main.tsx'],
  outfile: `${site}/demo/react/app.js`,
  jsx: 'automatic',
  minify: true,
  define: { 'process.env.NODE_ENV': '"production"' },
});
const demoFiles = ['html/index.html', 'react/index.html', 'demo.css', 'columns.js', 'source.js', 'docs.css', 'docs.js'];
for (const file of demoFiles) cpSync(`demo/web/${file}`, `${site}/demo/${file}`);

// The documentation's installation steps name the packages where this build puts them, and their version.
const artifacts = resolve('artifacts').replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('"', '&quot;');
const documentation = readFileSync('demo/web/index.html', 'utf8')
  .replaceAll('{{artifacts}}', () => artifacts)
  .replaceAll('{{version}}', () => version);
writeFileSync(`${site}/index.html`, documentation);

mkdirSync('artifacts');
run('npm pack --silent --workspace data-table-react --pack-destination artifacts');
run(`dotnet pack ${blazor} -c Release -p:Version=${version} -o artifacts -v quiet`);
// The Blazor demo is published on its own, as an application would, and served from /demo/blazor/.
run('dotnet publish demo/blazor -c Release -o artifacts/blazor -v quiet');
cpSync('artifacts/blazor/wwwroot', `${site}/demo/blazor`, { recursive: true });
run('dotnet publish demo/server -c Release -o artifacts/demo -v quiet');
