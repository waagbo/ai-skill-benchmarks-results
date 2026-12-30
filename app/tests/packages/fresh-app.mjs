// Helpers for the package tests: a new app in a temporary folder, shown in a browser.
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, extname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { chromium } from '@playwright/test';

export const repository = fileURLToPath(new URL('../..', import.meta.url));

export function createFolder(files) {
  const folder = mkdtempSync(join(tmpdir(), 'data-table-'));
  for (const [name, content] of Object.entries(files)) {
    mkdirSync(dirname(join(folder, name)), { recursive: true });
    writeFileSync(join(folder, name), content);
  }
  return { folder, remove: () => rmSync(folder, { recursive: true, force: true }) };
}

export function run(folder, command, args, env = {}) {
  try {
    return execFileSync(command, args, { cwd: folder, encoding: 'utf8', env: { ...process.env, ...env }, stdio: 'pipe' });
  } catch (error) {
    throw new Error(`${command} ${args.join(' ')} failed:\n${error.stdout}\n${error.stderr}`);
  }
}

const types = { '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.wasm': 'application/wasm' };

/** Opens the files of a folder in a browser, and collects what goes wrong on the page. */
export async function openSite(root) {
  const browser = await chromium.launch();
  const page = await browser.newPage();
  const problems = [];
  page.on('pageerror', (error) => problems.push(error.message));
  page.on('console', (message) => {
    // The component warns when a source fails, which a test does on purpose.
    if (message.type() === 'error') problems.push(message.text());
  });
  await page.route('http://app.test/**', (route) => {
    const path = new URL(route.request().url()).pathname;
    const file = join(root, path === '/' ? 'index.html' : path);
    try {
      return route.fulfill({ body: readFileSync(file), contentType: types[extname(file)] ?? 'application/octet-stream' });
    } catch {
      return route.fulfill({ status: 404 });
    }
  });
  await page.goto('http://app.test/');
  return { page, problems, close: () => browser.close() };
}
