import { fileURLToPath } from 'node:url';
import { expect, test, type Page } from '@playwright/test';
import * as esbuild from 'esbuild';

let script: string;

test.beforeAll(async () => {
  const built = await esbuild.build({
    entryPoints: [fileURLToPath(new URL('react-harness.tsx', import.meta.url))],
    bundle: true,
    format: 'esm',
    jsx: 'automatic',
    write: false,
    define: { 'process.env.NODE_ENV': '"production"' },
    logLevel: 'warning',
  });
  script = built.outputFiles[0]!.text;
});

async function harness(page: Page) {
  await page.route('http://react.test/**', route =>
    new URL(route.request().url()).pathname === '/app.js'
      ? route.fulfill({ contentType: 'text/javascript', body: script })
      : route.fulfill({ contentType: 'text/html; charset=utf-8', body: '<!doctype html><div id="app"></div><script type="module" src="/app.js"></script>' }),
  );
  await page.goto('http://react.test/');
}

const info = (page: Page) => page.locator('data-table.harness').getByTestId('page-info');
const heard = async (page: Page) => JSON.parse((await page.getByTestId('heard').textContent())!) as { page: number }[];
const first = (page: Page) => page.locator('data-table.harness').locator('[data-testid="row"]');
const press = (page: Page, name: string) => page.getByRole('button', { name, exact: true }).click();

test('props reach the element, the page among them', async ({ page }) => {
  await harness(page);
  await expect(info(page)).toHaveText('11–20 of 60');
  const table = page.locator('data-table.harness');
  await expect(table).toHaveAttribute('theme', 'dark');
  await expect(table).toHaveClass('harness');
  await expect(page.getByRole('table', { name: 'Harness' })).toBeVisible();
  await press(page, 'danish');
  await expect(table).toHaveAttribute('locale', 'da-DK');
  expect(await heard(page)).toEqual([]);
});

test('a changed view prop is set, and the application is not told of its own change', async ({ page }) => {
  await harness(page);
  await press(page, 'search');
  await expect(info(page)).toHaveText('1–10 of 10');
  await expect(page.locator('data-table.harness').getByTestId('search')).toHaveValue('Row 1');
  await press(page, 'sort');
  await expect(first(page).first()).toHaveText('Row 19');
  await press(page, 'read');
  await expect(page.getByTestId('read')).toContainText('"search":"Row 1"');
  expect(await heard(page)).toEqual([]);
});

test('onViewChange hears the user, and renders with new columns leave the open filter alone', async ({ page }) => {
  await harness(page);
  await page.locator('data-table.harness').getByTestId('filter-button').click();
  await page.getByTestId('filter-text').pressSequentially('Row 2');
  await expect(page.getByTestId('filter-text')).toBeFocused();
  await expect(info(page)).toHaveText('1–10 of 10');
  await expect.poll(async () => (await heard(page)).length).toBe(5);
  await page.keyboard.press('Escape');
  await page.locator('data-table.harness').getByTestId('page-size').selectOption('25');
  await expect(info(page)).toHaveText('1–10 of 10');
});

test('error and onRetry', async ({ page }) => {
  await harness(page);
  await press(page, 'fail');
  await page.getByTestId('table-retry').click();
  await expect(page.getByTestId('retries')).toHaveText('1');
  await expect(first(page)).toHaveCount(10);
});

test('a view prop with the same value on each render leaves what the user chose', async ({ page }) => {
  await harness(page);
  const literal = page.locator('data-table.literal');
  const heading = literal.locator('[data-testid="header"]');
  await expect(heading).toHaveAttribute('aria-sort', 'descending');
  await literal.getByTestId('sort-button').click();
  await expect(heading).not.toHaveAttribute('aria-sort');
  await page.getByRole('button', { name: 'render again' }).click();
  await expect(page.getByTestId('retries')).toHaveText('1');
  await expect(heading).not.toHaveAttribute('aria-sort');
});
