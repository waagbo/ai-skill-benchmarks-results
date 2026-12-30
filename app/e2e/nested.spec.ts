import { expect, test, type Page } from '@playwright/test';
import { openTable, setProperties } from './support/page.js';

const columns = [
  { field: 'id', header: 'Order' },
  { field: 'total', header: 'Total', type: 'number' },
];
const nested = {
  field: 'shipments',
  label: 'Shipments',
  columns: [
    { field: 'id', header: 'Shipment' },
    { field: 'weight', header: 'Weight', type: 'number' },
  ],
  nested: { field: 'items', label: 'Items', columns: [{ field: 'id', header: 'Item' }] },
};
const rows = [
  { id: 'O1', total: 1, shipments: [] },
  {
    id: 'O2',
    total: 2,
    shipments: [
      { id: 'S1', weight: 9, items: [{ id: 'I2' }, { id: 'I1' }] },
      { id: 'S2', weight: 3, items: [] },
    ],
  },
  { id: 'O3', total: 3, shipments: [{ id: 'S3', weight: 1, items: [{ id: 'I3' }] }] },
];

const row = (page: Page, id: string) => page.locator(`[data-testid="row"][data-row-id="${id}"]`);
const open = (page: Page, id: string) => row(page, id).getByTestId('open-button');
const ids = (page: Page, level: number) => page.locator(`[data-testid="row"][data-level="${level}"]`);
const rowIds = (page: Page, level: number) =>
  ids(page, level).evaluateAll((all) => all.map((each) => each.getAttribute('data-row-id')));
const sortBy = (page: Page, level: number, field: string) =>
  page
    .locator(`[data-testid="header"][data-level="${level}"][data-field="${field}"]`)
    .first()
    .getByTestId('sort-button');

test.describe('a few rows', () => {
  test.beforeEach(async ({ page }) => openTable(page, { columns, nested, rows }));

  test('opens two levels, only where there is something below', async ({ page }) => {
    await expect(open(page, 'O1')).toHaveCount(0);
    await expect(open(page, 'O2')).toHaveAccessibleName('Shipments of O2');
    await expect(open(page, 'O2')).toHaveAttribute('aria-expanded', 'false');

    await open(page, 'O2').click();
    await expect(open(page, 'O2')).toHaveAttribute('aria-expanded', 'true');
    await expect(open(page, 'O2')).toBeFocused();
    await expect(page.getByRole('table', { name: 'Shipments of O2' })).toBeVisible();
    await expect(open(page, 'S2')).toHaveCount(0);

    await open(page, 'S1').click();
    await expect(page.getByRole('table', { name: 'Items of S1' })).toBeVisible();
    expect(await rowIds(page, 1)).toEqual(['S1', 'S2']);
    expect(await rowIds(page, 2)).toEqual(['I2', 'I1']);
    await expect(page.locator('[data-testid="header"][data-level="2"]')).toHaveText(['Item']);
    await expect(page.getByTestId('filter-button')).toHaveCount(2);

    await open(page, 'O2').press('Enter');
    await expect(page.getByRole('table', { name: 'Shipments of O2' })).toHaveCount(0);
    await open(page, 'O2').press('Space');
    await expect(page.getByRole('table', { name: 'Items of S1' })).toBeVisible();
  });

  test('keeps the focus in a row that the application moves', async ({ page }) => {
    await open(page, 'O2').focus();
    await setProperties(page, { query: { sort: [{ field: 'total', direction: 'descending' }] } });

    await expect.poll(() => rowIds(page, 0)).toEqual(['O3', 'O2', 'O1']);
    await expect(open(page, 'O2')).toBeFocused();
  });

  test('sorts each nested table on its own', async ({ page }) => {
    await open(page, 'O2').click();
    await open(page, 'S1').click();
    await open(page, 'O3').click();

    await sortBy(page, 1, 'weight').click();
    await expect(sortBy(page, 1, 'weight')).toBeFocused();
    expect(await rowIds(page, 1)).toEqual(['S2', 'S1', 'S3']);
    await sortBy(page, 2, 'id').click();
    expect(await rowIds(page, 2)).toEqual(['I1', 'I2']);
    expect(await rowIds(page, 0)).toEqual(['O1', 'O2', 'O3']);
  });

  test('keeps rows open and nested tables sorted through sorting, filtering and paging', async ({ page }) => {
    await open(page, 'O2').click();
    await sortBy(page, 1, 'weight').click();

    await sortBy(page, 0, 'total').click();
    await sortBy(page, 0, 'total').click();
    expect(await rowIds(page, 0)).toEqual(['O3', 'O2', 'O1']);
    await expect(open(page, 'O2')).toHaveAttribute('aria-expanded', 'true');
    await page.getByTestId('search').fill('o1');
    await expect(ids(page, 1)).toHaveCount(0);
    await page.getByTestId('search').fill('');
    await expect(ids(page, 1)).toHaveCount(2);
    expect(await rowIds(page, 1)).toEqual(['S2', 'S1']);
  });
});

test('works with all rows of a large table on one page', async ({ page }) => {
  const many = Array.from({ length: 1000 }, (_, i) => ({
    id: `O${i}`,
    total: i,
    shipments: [{ id: `S${i}`, weight: 1, items: [] }],
  }));
  await openTable(page, { columns, nested, rows: many, query: { pageSize: 'all' } });
  const viewport = page.locator('.viewport');

  await open(page, 'O2').click();
  await expect(row(page, 'S2')).toBeVisible();
  await expect(page.getByRole('table').first()).toHaveAttribute('aria-rowcount', '1002');
  await expect(row(page, 'O3')).toHaveAttribute('aria-rowindex', '6');

  // The focused row stays, however far the table is scrolled.
  await viewport.evaluate((element) => (element.scrollTop = 1e9));
  await expect(row(page, 'O999')).toBeInViewport();
  await expect(open(page, 'O2')).toBeFocused();
  await expect(row(page, 'S2')).toHaveCount(1);
  expect(await page.getByTestId('row').count()).toBeLessThan(60);
  const end = await viewport.evaluate((element) => [
    element.scrollTop,
    element.scrollHeight - element.clientHeight,
  ]);
  expect(end[0]).toBe(end[1]);

  await viewport.evaluate((element) => (element.scrollTop = 0));
  await expect(row(page, 'S2')).toBeVisible();
  const [open3, under] = await Promise.all([row(page, 'O3').boundingBox(), row(page, 'S2').boundingBox()]);
  expect(open3?.y).toBeGreaterThan(under?.y ?? Infinity);
});
