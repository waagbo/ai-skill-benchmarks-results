import { expect, test } from '@playwright/test';
import { openTable, readQuery, setProperties } from './support/page.js';

const columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
];
const nested = { field: 'parts', label: 'Parts', columns: [{ field: 'code', header: 'Code' }] };
const rows = [
  { name: 'Desk lamp', price: 1, parts: [{ code: 'BULB-7' }] },
  { name: 'Notebook', price: 2, parts: [] },
  { name: 'Lamp shade', price: 3 },
];
const names = '[data-testid="cell"][data-field="name"]';

test('finds rows by their own text and by what is nested in them', async ({ page }) => {
  await openTable(page, { columns, nested, rows });
  const search = page.getByTestId('search');

  await search.fill('LAMP ');
  await expect(page.locator(names)).toHaveText(['Desk lamp', 'Lamp shade']);
  await expect(page.getByTestId('page-info')).toHaveText('1–2 of 2');
  await expect(page.getByRole('status')).toHaveText('2 results');
  expect(await readQuery(page)).toMatchObject({ search: 'LAMP ' });

  await search.fill('bulb');
  await expect(page.locator(names)).toHaveText(['Desk lamp']);
  await expect(page.getByRole('status')).toHaveText('1 result');

  await search.fill('');
  await expect(page.getByTestId('row')).toHaveCount(3);
});

test('says when nothing is found, and only then', async ({ page }) => {
  await openTable(page, { columns, rows });
  await expect(page.getByTestId('table-empty')).toHaveCount(0);

  await page.getByTestId('search').fill('xyz');
  await expect(page.getByTestId('table-empty')).toContainText('Nothing found');
  await expect(page.getByTestId('page-info')).toHaveText('0–0 of 0');
  await expect(page.getByTestId('page-info')).toHaveAttribute('data-total', '0');
  await expect(page.getByRole('status')).toHaveText('Nothing found');

  await page.getByTestId('search').fill('note');
  await expect(page.getByTestId('table-empty')).toHaveCount(0);
});

test('shows loading until there are rows', async ({ page }) => {
  await openTable(page, { columns });
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await expect(page.getByTestId('table-empty')).toHaveCount(0);

  await setProperties(page, { rows });
  await expect(page.getByTestId('table-loading')).toHaveCount(0);
});

test('shows a search set by the application, also over text being typed', async ({ page }) => {
  await openTable(page, { columns, rows });
  await page.getByTestId('search').fill('desk');
  await setProperties(page, { query: { search: 'note' } });

  await expect(page.getByTestId('search')).toHaveValue('note');
  await expect(page.locator(names)).toHaveText(['Notebook']);
  await page.waitForTimeout(150);
  await expect(page.getByTestId('search')).toHaveValue('note');
});
