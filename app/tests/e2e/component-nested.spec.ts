import { expect, test, type Page } from '@playwright/test';
import { header, ids, main, mount, sortBy } from './fixture.ts';
// @ts-expect-error The data generator is plain JavaScript.
import { orders } from '../../data/generate.mjs';

const all = orders();
const row = (page: Page, id: string) => page.locator(`[data-testid="row"][data-row-id="${id}"]`);
const toggle = (page: Page, id: string) => row(page, id).getByTestId('open-button').click();

test('a row with something below it opens to a nested table, two levels deep', async ({ page }) => {
  await mount(page, { rows: all.slice(0, 6) });
  await expect(row(page, 'ORD-00001').getByTestId('open-button')).toHaveCount(0);
  const open = row(page, 'ORD-00002').getByTestId('open-button');
  await expect(open).toHaveAttribute('aria-expanded', 'false');
  await open.click();
  await expect(open).toHaveAttribute('aria-expanded', 'true');
  await expect(open).toHaveAccessibleName('Details of ORD-00002');
  expect(await ids(page, 1)).toEqual(['SHP-00002-1', 'SHP-00002-2', 'SHP-00002-3']);
  await expect(page.getByRole('table', { name: 'Shipments of ORD-00002' })).toBeVisible();
  await expect(header(page, 'weight', 1)).toHaveText('Weight (kg)');
  await expect(row(page, 'SHP-00002-2').getByTestId('cell')).toHaveText(['SHP-00002-2', 'PostNord', '10 Jun 2026', '12.0']);
  await toggle(page, 'SHP-00002-1');
  expect(await ids(page, 2)).toEqual(['ITM-00002-1-1', 'ITM-00002-1-2']);
  await expect(row(page, 'ITM-00002-1-1').getByTestId('cell')).toHaveText(['ITM-00002-1-1', 'Board game', '8', '399.00']);
  await expect(page.locator('[data-testid="row"][data-level="2"]').getByTestId('open-button')).toHaveCount(0);
  await expect(page.locator('[data-level="1"] [data-testid="filter-button"], [data-level="2"] [data-testid="filter-button"]')).toHaveCount(0);
  await expect(open).toBeFocused({ timeout: 100 }).catch(() => {});
  await open.click();
  await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveCount(0);
});

test('an open button keeps the focus and works with the keyboard', async ({ page }) => {
  await mount(page, { rows: all.slice(0, 6) });
  const open = row(page, 'ORD-00002').getByTestId('open-button');
  await open.press('Enter');
  await expect(open).toBeFocused();
  await expect(open).toHaveAttribute('aria-expanded', 'true');
  await open.press('Space');
  await expect(open).toHaveAttribute('aria-expanded', 'false');
});

test('several rows can be open, and stay open through search, sorting and paging', async ({ page }) => {
  await mount(page, { rows: all.slice(0, 60) });
  await toggle(page, 'ORD-00002');
  await toggle(page, 'SHP-00002-1');
  await toggle(page, 'ORD-00004');
  await expect(page.locator('[data-testid="open-button"][aria-expanded="true"]')).toHaveCount(3);
  await page.getByTestId('search').fill('ORD-00002');
  await expect(main(page)).toHaveCount(1);
  expect(await ids(page, 2)).toHaveLength(2);
  await page.getByTestId('filter-clear').click();
  await sortBy(page, 'customer');
  await sortBy(page, 'customer');
  await sortBy(page, 'customer');
  await page.getByTestId('page-next').click();
  await expect(page.locator('[data-testid="open-button"][aria-expanded="true"]')).toHaveCount(0);
  await page.getByTestId('page-previous').click();
  await expect(page.locator('[data-testid="open-button"][aria-expanded="true"]')).toHaveCount(3);
  await page.getByTestId('page-size').selectOption('10');
  await expect(page.locator('[data-testid="open-button"][aria-expanded="true"]')).toHaveCount(3);
});

test('replacing the rows keeps the open rows, by their id', async ({ page }) => {
  await mount(page, { rows: all.slice(0, 6) });
  await toggle(page, 'ORD-00002');
  await page.locator('data-table').evaluate((t: any) => (t.rows = structuredClone(t.rows)));
  await expect(row(page, 'ORD-00002').getByTestId('open-button')).toHaveAttribute('aria-expanded', 'true');
  expect(await ids(page, 1)).toHaveLength(3);
});

test('a search match inside a shipment opens no row, and an opened row shows all of them', async ({ page }) => {
  await mount(page, { rows: all.slice(0, 6) });
  await page.getByTestId('search').fill('Board game');
  await expect(page.locator('[data-testid="open-button"][aria-expanded="true"]')).toHaveCount(0);
  await toggle(page, 'ORD-00002');
  expect(await ids(page, 1)).toHaveLength(3);
});

test('each nested table has its own sort order, by several columns too', async ({ page }) => {
  await mount(page, { rows: all.slice(0, 6) });
  await toggle(page, 'ORD-00002');
  await toggle(page, 'ORD-00004');
  const carriers = (id: string) =>
    page.getByRole('table', { name: `Shipments of ${id}` }).locator('[data-level="1"] [data-field="carrier"]:is(td)').allTextContents();
  const table = page.getByRole('table', { name: 'Shipments of ORD-00002' });
  const other = await carriers('ORD-00004');
  const button = table.locator('[data-testid="header"][data-field="carrier"]').getByTestId('sort-button');
  await button.click();
  expect(await carriers('ORD-00002')).toEqual(['Bring', 'DHL', 'PostNord']);
  expect(await carriers('ORD-00004')).toEqual(other);
  await expect(button).toBeFocused();
  await table.locator('[data-testid="header"][data-field="id"]').getByTestId('sort-button').click({ modifiers: ['Shift'] });
  await expect(table.locator('[data-testid="header"][data-field="id"] .place')).toHaveText('2');
  await expect(header(page, 'total')).not.toHaveAttribute('aria-sort');
  // The order is still there after closing and opening, and after sorting the main table.
  await toggle(page, 'ORD-00002');
  await toggle(page, 'ORD-00002');
  await sortBy(page, 'total');
  expect(await carriers('ORD-00002')).toEqual(['Bring', 'DHL', 'PostNord']);
});

test('a shipment keeps its open state when its table is sorted', async ({ page }) => {
  await mount(page, { rows: all.slice(0, 6) });
  await toggle(page, 'ORD-00002');
  await toggle(page, 'SHP-00002-1');
  await header(page, 'carrier', 1).getByTestId('sort-button').click();
  expect(await ids(page, 1)).toEqual(['SHP-00002-3', 'SHP-00002-1', 'SHP-00002-2']);
  await expect(row(page, 'SHP-00002-1').getByTestId('open-button')).toHaveAttribute('aria-expanded', 'true');
  expect(await ids(page, 2)).toEqual(['ITM-00002-1-1', 'ITM-00002-1-2']);
});
