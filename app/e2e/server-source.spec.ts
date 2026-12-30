import { expect, test, type Page } from '@playwright/test';
import { openBlankPage, loadComponent, readQuery, setProperties } from './support/page.js';

const columns = [{ field: 'n', header: 'N', type: 'number' }];

interface Call {
  query: { page: number; search: string };
  signal: AbortSignal;
  resolve(reply: unknown): void;
  reject(error: Error): void;
}
declare global {
  interface Window {
    calls: Call[];
  }
}

/** A table whose server is the test: each request waits to be answered. */
test.beforeEach(async ({ page }) => {
  await openBlankPage(page);
  await loadComponent(page);
  await page.evaluate((columns) => {
    window.calls = [];
    const table = document.querySelector('data-table');
    if (!table) return;
    table.columns = columns;
    table.dataSource = (query, { signal }) =>
      new Promise((resolve, reject) => window.calls.push({ query, signal, resolve, reject }));
  }, columns as never);
});

const calls = (page: Page) => page.evaluate(() => window.calls.length);
const reply = (page: Page, index: number, first: number, total: number) =>
  page.evaluate(
    ([index, first, total]) => {
      const rows = Array.from({ length: Math.min(25, total as number) }, (_, i) => ({
        n: (first as number) + i,
      }));
      window.calls[index as number]?.resolve({ rows, total });
    },
    [index, first, total],
  );
const fail = (page: Page, index: number) =>
  page.evaluate((index) => window.calls[index]?.reject(new Error('offline')), index);
const firstCell = (page: Page) => page.getByTestId('cell').first();
const info = (page: Page) => page.getByTestId('page-info');

test('shows loading, then the page the server gives', async ({ page }) => {
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await expect(info(page)).toHaveText('');
  await reply(page, 0, 1, 80);

  await expect(firstCell(page)).toHaveText('1');
  await expect(info(page)).toHaveText('1–25 of 80');
  await expect(page.getByTestId('table-loading')).toHaveCount(0);
  await expect(page.getByRole('status')).toHaveText('80 results');
});

test('removes old rows at once and keeps the total while turning pages', async ({ page }) => {
  await reply(page, 0, 1, 80);
  await page.getByTestId('page-next').click();

  await expect(page.getByTestId('row')).toHaveCount(0);
  await expect(info(page)).toHaveText('26–50 of 80');
  await expect(page.getByTestId('page-next')).toBeEnabled();
  await expect(page.getByTestId('table-loading')).toBeVisible();
});

test('waits for typing to stop and hides the total after a new search', async ({ page }) => {
  await reply(page, 0, 1, 80);
  await page.getByTestId('search').pressSequentially('abc', { delay: 60 });
  expect(await calls(page)).toBe(1);

  await expect.poll(() => calls(page)).toBe(2);
  await expect(info(page)).toHaveText('');
  expect(await page.evaluate(() => window.calls[1]?.query.search)).toBe('abc');
});

test('shows only the reply to the latest query', async ({ page }) => {
  await reply(page, 0, 1, 80);
  await page.getByTestId('page-next').click();
  await page.getByTestId('page-next').click();
  await expect.poll(() => calls(page)).toBe(3);
  await reply(page, 2, 51, 80);
  await reply(page, 1, 26, 80);

  await expect(firstCell(page)).toHaveText('51');
  expect(await page.evaluate(() => window.calls[1]?.signal.aborted)).toBe(true);
});

test('offers to try again after a failure, and tells the application', async ({ page }) => {
  await reply(page, 0, 1, 80);
  await page.getByTestId('page-next').click();
  await fail(page, 1);

  await expect(page.getByTestId('table-error')).toContainText('The rows could not be loaded');
  await expect(page.getByTestId('row')).toHaveCount(0);
  await expect(info(page)).toHaveText('26–50 of 80');
  await expect(page.getByRole('status')).toHaveText('The rows could not be loaded');

  const retried = page.evaluate(
    () => new Promise((resolve) => document.addEventListener('data-table-retry', () => resolve(true))),
  );
  await page.getByTestId('table-retry').press('Enter');
  expect(await retried).toBe(true);
  await expect(page.getByTestId('search')).toBeFocused();
  await expect(page.getByTestId('table-error')).toHaveCount(0);
  await reply(page, 2, 26, 80);
  await expect(firstCell(page)).toHaveText('26');
});

test('moves a page past the end to the last page', async ({ page }) => {
  await reply(page, 0, 1, 80);
  await setProperties(page, { query: { page: 9 } });
  await expect.poll(() => calls(page)).toBe(2);
  await page.evaluate(() => window.calls[1]?.resolve({ rows: [], total: 80 }));

  await expect.poll(() => calls(page)).toBe(3);
  expect(await readQuery(page)).toMatchObject({ page: 4 });
  await expect(page.getByTestId('table-empty')).toHaveCount(0);
});

test('asks again on reload, and shows the states the application sets', async ({ page }) => {
  await reply(page, 0, 1, 80);
  await page.evaluate(() => document.querySelector('data-table')?.reload());
  await expect.poll(() => calls(page)).toBe(2);
  await reply(page, 1, 1, 80);

  await setProperties(page, { loading: true });
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await expect(page.getByTestId('row')).toHaveCount(0);
  await setProperties(page, { loading: false, error: true });
  await expect(page.getByTestId('table-error')).toBeVisible();
  await expect(page.getByTestId('table-loading')).toHaveCount(0);
  await setProperties(page, { error: false });
  await expect(firstCell(page)).toHaveText('1');
  expect(await calls(page)).toBe(2);
});
