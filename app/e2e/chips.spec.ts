import { expect, test } from '@playwright/test';
import { openTable, readQuery, setProperties } from './support/page.js';

const columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number', decimals: 2 },
];
const rows = Array.from({ length: 60 }, (_, i) => ({ name: `Item ${i}`, price: i }));
const query = {
  search: 'item',
  filters: [
    { field: 'name', type: 'text', text: '1' },
    { field: 'price', type: 'range', from: 10, to: 20 },
  ],
  sort: [{ field: 'price', direction: 'descending' }],
  pageSize: 10,
};

test.beforeEach(async ({ page }) => openTable(page, { columns, rows }));

test('shows the active filters above the table and removes them', async ({ page }) => {
  await expect(page.getByTestId('filter-clear')).toHaveCount(0);
  await setProperties(page, { query });
  const chips = page.getByRole('list', { name: 'Active filters' }).getByRole('listitem');

  await expect(chips).toHaveText(['Name: “1”', 'Price: 10.00 – 20.00']);
  await page.getByRole('button', { name: 'Remove filter Name: “1”' }).click();
  await expect(chips).toHaveText(['Price: 10.00 – 20.00']);
  await expect(page.getByRole('button', { name: 'Remove filter Price: 10.00 – 20.00' })).toBeFocused();
  await expect(page.getByTestId('page-info')).toHaveText('1–10 of 11');
  await page.keyboard.press('Enter');
  await expect(chips).toHaveCount(0);
  await expect(page.getByTestId('search')).toBeFocused();
});

test('clears the search and every filter, keeping the sort order and page size', async ({ page }) => {
  await setProperties(page, { query });
  await page.getByTestId('filter-clear').click();

  await expect(page.getByTestId('filter-clear')).toHaveCount(0);
  await expect(page.getByTestId('search')).toHaveValue('');
  await expect(page.getByTestId('search')).toBeFocused();
  await expect(page.getByTestId('page-info')).toHaveText('1–10 of 60');
  expect(await readQuery(page)).toEqual({ ...query, search: '', filters: [], page: 1 });
});

test('offers to clear a search alone', async ({ page }) => {
  await page.getByTestId('search').fill('item 5');

  await expect(page.getByTestId('filter-clear')).toBeVisible();
});

test('shows everything of a query that the application sets', async ({ page }) => {
  await setProperties(page, { query: { ...query, filters: [query.filters[1]], page: 2 } });

  await expect(page.getByTestId('search')).toHaveValue('item');
  await expect(page.locator('[data-field="price"][data-testid="header"]')).toHaveAttribute(
    'aria-sort',
    'descending',
  );
  await expect(page.getByTestId('page-size')).toHaveValue('10');
  await expect(page.getByTestId('page-info')).toHaveText('11–11 of 11');
});
