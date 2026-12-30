// What the application does must not take away what the user is typing.
import { expect, test, type Page } from '@playwright/test';
import { openTable, readQuery, setProperties } from './support/page.js';

const columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
];
const rows = [
  { name: 'Lamp', price: 349 },
  { name: 'Book', price: 49 },
];

/**
 * Gives the table its rows again while each input event is on its way, as React does when rows
 * arrive at that moment: it listens first, and applies what is waiting before the event goes on.
 */
const setRowsOnEveryInput = (page: Page) =>
  page.evaluate(() => {
    const table = document.querySelector('data-table') as unknown as { rows: object[] };
    document.addEventListener('input', () => (table.rows = [...table.rows]), true);
  });

test.beforeEach(async ({ page }) => {
  await openTable(page, { columns, rows });
});

test('keeps the search being typed when rows arrive', async ({ page }) => {
  await setRowsOnEveryInput(page);
  await page.getByTestId('search').pressSequentially('boo');

  await expect(page.getByTestId('row')).toHaveCount(1);
  await expect(page.getByTestId('search')).toHaveValue('boo');
});

test('keeps a filter open, with what is being typed, when rows arrive', async ({ page }) => {
  await page.locator('[data-field="name"] [data-testid="filter-button"]').click();
  await setRowsOnEveryInput(page);
  await page.getByTestId('filter-text').pressSequentially('boo');

  await expect(page.getByTestId('row')).toHaveCount(1);
  await expect(page.getByTestId('filter-text')).toHaveValue('boo');
  await expect(page.getByTestId('filter-text')).toBeFocused();
});

test('keeps what is being typed when the application hands the same query back', async ({ page }) => {
  // As a React application with the query as state does after every change.
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as unknown as { query: object };
    document.addEventListener('data-table-query-change', () => (table.query = { ...table.query }));
  });
  await page.getByTestId('search').fill('boo');
  // A change that takes effect at once, before the typed search has.
  await page.locator('[data-field="price"] [data-testid="sort-button"]').dispatchEvent('click');

  await expect(page.getByTestId('row')).toHaveCount(1);
  await expect(page.getByTestId('search')).toHaveValue('boo');
});

test('lets a search set by the application replace one being typed', async ({ page }) => {
  await page.getByTestId('search').fill('boo');
  await setProperties(page, { query: { search: 'lamp' } });

  await expect(page.getByTestId('search')).toHaveValue('lamp');
  await page.waitForTimeout(150);
  expect(await readQuery(page)).toMatchObject({ search: 'lamp' });
});
