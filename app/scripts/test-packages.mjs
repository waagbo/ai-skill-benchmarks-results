// Installs the two packages of the build in brand-new projects, builds those, and uses every part of
// the API in a browser. Run `npm run build` first.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import { extname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { chromium, expect } from '@playwright/test';

process.chdir(fileURLToPath(new URL('..', import.meta.url)));
const dist = resolve('dist');
const fixtures = resolve('scripts/fresh-projects');
const tgz = join(dist, 'data-table-react-1.0.0.tgz');
for (const file of [tgz, join(dist, 'DataTable.Blazor.1.0.0.nupkg')]) {
  assert.ok(existsSync(file), `${file} is missing: run npm run build first`);
}

// Outside the repository, so that nothing of it is picked up.
const work = mkdtempSync(join(tmpdir(), 'data-table-packages-'));
const copy = (from, to, values = {}) => {
  let text = readFileSync(join(fixtures, from), 'utf8');
  for (const [name, value] of Object.entries(values)) text = text.replaceAll(name, value);
  writeFileSync(join(work, to), text);
};
const run = (cwd, command, args, env = {}) => {
  try {
    execFileSync(command, args, {
      cwd,
      stdio: ['ignore', 'pipe', 'inherit'],
      env: { ...process.env, ...env },
      shell: process.platform === 'win32',
    });
  } catch (error) {
    // The compilers write their errors to the standard output.
    console.error(String(error.stdout));
    throw new Error(`${command} ${args.join(' ')} failed`, { cause: error });
  }
};

const TYPES = {
  '.html': 'text/html',
  '.js': 'text/javascript',
  '.json': 'application/json',
  '.wasm': 'application/wasm',
  '.css': 'text/css',
};
async function serve(folder) {
  const server = createServer((request, response) => {
    const path = new URL(request.url, 'http://localhost').pathname;
    const file = join(folder, path === '/' ? 'index.html' : path);
    if (!file.startsWith(folder) || !existsSync(file)) return response.writeHead(404).end();
    response.writeHead(200, { 'content-type': TYPES[extname(file)] ?? 'application/octet-stream' });
    response.end(readFileSync(file));
  });
  await new Promise((done) => server.listen(0, done));
  return { url: `http://localhost:${server.address().port}/`, close: () => server.close() };
}

/** Both fresh applications show the same three tables; this uses them. */
async function use(browser, folder, name) {
  const server = await serve(folder);
  const page = await browser.newPage();
  const errors = [];
  page.on('pageerror', (error) => errors.push(error.message));
  await page.goto(server.url);
  const table = (label) =>
    page.locator('data-table').filter({ has: page.getByRole('table', { name: label, exact: true }) });
  const things = table('Things');
  const served = table('Served');
  const host = table('Host states');
  const log = page.locator('#log');

  await expect(things.getByTestId('row')).toHaveCount(10, { timeout: 60_000 });
  await expect(things.getByTestId('row').first()).toHaveAttribute('data-row-id', 'C0');
  await expect(things.getByTestId('cell').nth(1)).toHaveText('1.234,5');
  await expect(things.locator('[part="frame"]')).toHaveCSS('background-color', 'rgb(22, 27, 34)');
  await expect(things).toHaveClass('mine');
  await things.getByTestId('open-button').first().click();
  await expect(things.getByRole('table', { name: 'Parts of C0' })).toBeVisible();

  // Both applications give these columns anew at every render; the table is not disturbed by it.
  const sort = things.getByTestId('sort-button').first();
  for (const sorted of [1, 1, 0]) {
    await sort.press('Enter');
    await expect(log).toContainText(`sorted=${sorted}`);
    await page.waitForTimeout(300);
    await expect(sort).toBeFocused();
  }

  await things.getByTestId('page-next').click();
  await expect(log).toContainText('page=2');
  await expect(things.getByTestId('row').first()).toHaveAttribute('data-row-id', 'C10');
  await page.locator('#search').click();
  await expect(things.getByTestId('search')).toHaveValue('C2');
  await expect(things.getByTestId('page-info')).toHaveText('1–10 of 11');
  await page.locator('#all').click();
  await expect(things.getByTestId('page-size')).toHaveValue('all');
  await expect(things.getByTestId('row')).toHaveCount(11);

  await expect(served.getByTestId('page-info')).toHaveText('1–25 of 30');
  await expect(log).toContainText('loads=1 ');
  await page.locator('#reload').click();
  await expect(log).toContainText('loads=2 ');

  await expect(host.getByTestId('table-error')).toBeVisible();
  await host.getByTestId('table-retry').click();
  await expect(log).toContainText('retries=1');
  await expect(host.getByTestId('table-loading')).toBeVisible();

  // A page size that is written counts, also with a bound query; one in the query counts over it.
  const typed = table('Typed');
  const info = typed.getByTestId('page-info');
  await expect(info).toHaveText('1–10 of 30');
  await page.locator('#restore').click();
  await expect(info).toHaveText('1–25 of 30');
  await typed.getByTestId('page-size').selectOption('10');
  await expect(info).toHaveText('1–10 of 30');

  // Dates with a time and, in Blazor, an enum are shown and filtered as dates and statuses.
  await expect(typed.getByTestId('cell').nth(1)).toHaveText('1 Mar 2026');
  await expect(typed.getByTestId('cell').nth(2)).toHaveText('New');
  await typed.locator('[data-testid="header"][data-field="stage"]').getByTestId('filter-button').click();
  await typed.locator('[data-testid="filter-option"][data-value="Sent"]').check();
  await expect(info).toHaveText('1–10 of 15');
  await typed.getByTestId('filter-clear').click();
  await expect(info).toHaveText('1–10 of 30');
  await page.locator('#later').click();
  await expect(info).toHaveText('1–10 of 15');

  // Rows that are taken away are gone from the table too.
  await page.locator('#drop').click();
  await expect(things.getByTestId('table-loading')).toBeVisible();
  await expect(things.getByTestId('row')).toHaveCount(0);

  assert.deepEqual(errors, []);
  await page.close();
  server.close();
  console.log(`${name}: the package works in a fresh project`);
}

const browser = await chromium.launch();
try {
  // React 19 with TypeScript.
  const react = join(work, 'react');
  run(work, 'node', ['-e', "require('fs').mkdirSync('react')"]);
  copy('react/package.json', 'react/package.json', { TGZ: tgz.replaceAll('\\', '/') });
  copy('react/tsconfig.json', 'react/tsconfig.json');
  copy('react/main.tsx', 'react/main.tsx');
  copy('react/index.html', 'react/index.html');
  run(react, 'npm', ['install', '--no-audit', '--no-fund']);
  run(react, 'npx', ['tsc', '-p', '.']);
  run(react, 'npx', [
    'esbuild',
    'main.tsx',
    '--bundle',
    '--format=esm',
    '--jsx=automatic',
    '--outfile=main.js',
    '--define:process.env.NODE_ENV="production"',
    '--log-level=warning',
  ]);
  await use(browser, react, 'data-table-react');

  // Blazor WebAssembly, from the template of the SDK, with its own package cache so that an older
  // build of the package with the same version cannot be picked up.
  const env = { NUGET_PACKAGES: join(work, 'nuget') };
  run(work, 'dotnet', ['new', 'blazorwasm', '-o', 'FreshApp', '--no-restore'], env);
  copy('blazor/nuget.config', 'FreshApp/nuget.config', { DIST: dist });
  copy('blazor/Home.razor', 'FreshApp/Pages/Home.razor');
  const app = join(work, 'FreshApp');
  run(app, 'dotnet', ['add', 'package', 'DataTable.Blazor', '--version', '1.0.0'], env);
  run(app, 'dotnet', ['publish', '-c', 'Release', '-o', 'out', '--nologo'], env);
  await use(browser, join(app, 'out', 'wwwroot'), 'DataTable.Blazor');
} finally {
  await browser.close();
  rmSync(work, { recursive: true, force: true });
}
