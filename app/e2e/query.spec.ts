import { expect, test } from '@playwright/test';
import { loadComponent, openBlankPage, openTable, readQuery, setProperties } from './support/page.js';

const columns = [{ field: 'name', header: 'Name' }];

test('the query can be set before the columns and rows arrive', async ({ page }) => {
  await openTable(page, { query: { search: 'a', sort: [{ field: 'name', direction: 'descending' }] } });
  await setProperties(page, { columns, rows: [{ name: 'a' }] });

  expect(await readQuery(page)).toEqual({
    search: 'a',
    filters: [],
    sort: [{ field: 'name', direction: 'descending' }],
    page: 1,
    pageSize: 25,
  });
});

test('page-size sets the number of rows per page', async ({ page }) => {
  await openBlankPage(page, '<data-table page-size="all"></data-table>');
  await loadComponent(page);

  expect(await readQuery(page)).toMatchObject({ pageSize: 'all' });
});

test('assigning a query fires no event, and the query read is a copy', async ({ page }) => {
  await openTable(page, { columns, rows: [] });
  const events = await page.evaluate(() => {
    const table = document.querySelector('data-table');
    if (!table) return -1;
    let count = 0;
    table.addEventListener('data-table-query-change', () => count++);
    table.query = { search: 'x' };
    table.query.search = 'changed outside';
    return count;
  });

  expect(events).toBe(0);
  expect(await readQuery(page)).toMatchObject({ search: 'x' });
});

test('a query read from one table and set on a new one shows the same rows, with nothing stored', async ({
  page,
}) => {
  const table = {
    columns: [
      { field: 'name', header: 'Name' },
      { field: 'price', header: 'Price', type: 'number' },
    ],
    rows: Array.from({ length: 90 }, (_, i) => ({
      name: `${i % 3 ? 'Lamp' : 'Book'} ${i}`,
      price: (i * 37) % 101,
    })),
  };
  await openTable(page, table);
  await page.getByTestId('page-size').selectOption('10');
  await page.getByTestId('search').fill('lamp');
  await page.locator('[data-field="price"] [data-testid="filter-button"]').click();
  await page.getByTestId('filter-from').fill('20');
  await page.keyboard.press('Escape');
  await page.locator('[data-field="price"] [data-testid="sort-button"]').click();
  await page.getByTestId('page-next').click();
  await expect(page.getByTestId('page-info')).toHaveText(/^11–20 of /);
  const query = await readQuery(page);
  const shown = await page.getByTestId('cell').allTextContents();
  const info = (await page.getByTestId('page-info').textContent()) as string;
  const stored = () =>
    page.evaluate(() => [localStorage.length, sessionStorage.length, document.cookie, location.href]);
  expect(await stored()).toEqual([0, 0, '', 'http://table.test/']);

  await openTable(page, { ...table, query });

  await expect(page.getByTestId('page-info')).toHaveText(info);
  await expect(page.getByTestId('cell')).toHaveText(shown);
  await expect(page.getByTestId('search')).toHaveValue('lamp');
  await expect(page.getByRole('listitem')).toHaveCount(1);
});
