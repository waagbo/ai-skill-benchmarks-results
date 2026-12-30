// Builds the JavaScript: the web component, the React package and the React demo.
import { execFileSync } from 'node:child_process';
import { cpSync, rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import * as esbuild from 'esbuild';

const root = fileURLToPath(new URL('..', import.meta.url));
const at = path => `${root}${path}`;
const tsc = args => execFileSync(process.execPath, [at('node_modules/typescript/bin/tsc'), ...args], { cwd: root, stdio: 'inherit' });
const common = { bundle: true, format: 'esm', target: 'es2022', sourcemap: false, logLevel: 'warning' };

export async function buildComponent() {
  await esbuild.build({ ...common, entryPoints: [at('packages/data-table/src/index.ts')], outfile: at('packages/data-table/dist/data-table.js'), minify: true });
}

export function buildComponentTypes() {
  rmSync(at('packages/data-table/dist/types'), { recursive: true, force: true });
  tsc(['-p', 'packages/data-table/tsconfig.build.json']);
}

export async function buildReact() {
  const dist = 'packages/data-table-react/dist';
  rmSync(at(dist), { recursive: true, force: true });
  // The element is part of the package, so that installing it needs nothing else but React.
  await esbuild.build({ ...common, entryPoints: [at('packages/data-table-react/src/index.ts')], outfile: at(`${dist}/index.js`), external: ['react', 'react-dom'], banner: { js: "'use client';" } });
  tsc(['-p', 'packages/data-table-react/tsconfig.build.json']);
}

/** The scripts of the demo site, and the component at the root of it. */
export async function buildDemos() {
  const www = 'demo/server/wwwroot';
  cpSync(at('packages/data-table/dist/data-table.js'), at(`${www}/data-table.js`));
  cpSync(at('packages/data-table/dist/data-table.js'), at('blazor/DataTable.Blazor/wwwroot/data-table.js'));
  await esbuild.build({ ...common, entryPoints: [at('demo/shared/columns.ts'), at('demo/shared/orders.ts')], outdir: at(`${www}/demo/shared`), bundle: false });
  await esbuild.build({
    ...common,
    entryPoints: [at('demo/react/main.tsx')],
    outfile: at(`${www}/demo/react.js`),
    jsx: 'automatic',
    minify: true,
    define: { 'process.env.NODE_ENV': '"production"' },
  });
}
