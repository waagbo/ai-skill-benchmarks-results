import { expect, test } from '@playwright/test';
import { allOrders, header, ids, main, mount, sortBy } from './fixture.ts';

const listen = (page: import('@playwright/test').Page) =>
  page.evaluate(() => {
    (window as any).heard = [];
    document.querySelector('data-table')!.addEventListener('view-change', (e: any) => (window as any).heard.push(e.detail));
  });
const heard = (page: import('@playwright/test').Page) => page.evaluate(() => (window as any).heard);

test('an application reads and sets the view', async ({ page }) => {
  await mount(page, { rows: allOrders });
  const table = page.locator('data-table');
  const view = {
    search: 'berg',
    filters: { status: { values: ['Shipped', 'Delivered'] }, total: { from: 5000, to: 20000 } },
    sort: [{ field: 'total', direction: 'desc' }],
    page: 2,
    pageSize: 10,
  };
  await listen(page);
  await table.evaluate((t, view) => Object.assign(t, view), view);
  await expect(page.getByTestId('page-info')).toHaveText('11–20 of 246');
  await expect(page.getByTestId('search')).toHaveValue('berg');
  await expect(page.getByTestId('page-size')).toHaveValue('10');
  await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'descending');
  expect(await table.evaluate((t: any) => ({ search: t.search, filters: t.filters, sort: t.sort, page: t.page, pageSize: t.pageSize }))).toEqual(view);
  expect(await heard(page)).toEqual([]);
});

test('the table tells the application what the user changes', async ({ page }) => {
  await mount(page);
  await listen(page);
  await sortBy(page, 'total');
  await page.getByTestId('page-next').click();
  await page.getByTestId('search').fill('a');
  await page.getByTestId('page-size').selectOption('all');
  const sort = [{ field: 'total', direction: 'asc' }];
  expect(await heard(page)).toEqual([
    { search: '', filters: {}, sort, page: 1, pageSize: 25 },
    { search: '', filters: {}, sort, page: 2, pageSize: 25 },
    { search: 'a', filters: {}, sort, page: 1, pageSize: 25 },
    { search: 'a', filters: {}, sort, page: 1, pageSize: 'all' },
  ]);
});

test('a page past the end shows the last page', async ({ page }) => {
  await mount(page);
  const read = await page.locator('data-table').evaluate((t: any) => {
    t.page = 99;
    return t.page;
  });
  expect(read).toBe(3);
  await expect(page.getByTestId('page-info')).toHaveText('51–60 of 60');
});

test('new rows keep the search, filters, sort order and page', async ({ page }) => {
  await mount(page, { rows: allOrders.slice(0, 100), view: { search: 'o', sort: [{ field: 'customer', direction: 'asc' }] } });
  await page.getByTestId('page-next').click();
  await page.locator('data-table').evaluate((t: any, rows) => (t.rows = rows), allOrders.slice(0, 200));
  await expect(page.getByTestId('page-info')).toContainText('26–50 of');
  await expect(page.getByTestId('search')).toHaveValue('o');
  await expect(header(page, 'customer')).toHaveAttribute('aria-sort', 'ascending');
  await page.locator('data-table').evaluate((t: any, rows) => (t.rows = rows), allOrders.slice(0, 5));
  await expect(main(page)).toHaveCount((await ids(page)).length);
  await expect(page.getByTestId('page-info')).toContainText('1–');
  expect(await page.locator('data-table').evaluate((t: any) => t.page)).toBe(1);
});

test('a filter that the application sets shows in the open filter', async ({ page }) => {
  await mount(page);
  await header(page, 'customer').getByTestId('filter-button').click();
  await page.locator('data-table').evaluate((t: any) => (t.filters = { customer: { text: 'berg' } }));
  await expect(page.getByTestId('filter-text')).toHaveValue('berg');
});

test('filters that the application sets leave the user in the open filter', async ({ page }) => {
  await mount(page);
  const set = (filters: object) => page.locator('data-table').evaluate((t: any, filters) => (t.filters = { ...t.filters, ...filters }), filters);
  await header(page, 'customer').getByTestId('filter-button').click();
  await page.getByTestId('filter-text').fill('ber');
  await set({ country: { text: 'a' } });
  await page.keyboard.type('g');
  await expect(page.getByTestId('filter-text')).toHaveValue('berg');

  await header(page, 'status').getByTestId('filter-button').click();
  const packed = page.locator('[data-testid="filter-option"][data-value="Packed"]');
  await packed.focus();
  await set({ status: { values: ['New'] } });
  await expect(page.locator('[data-testid="filter-option"][data-value="New"]')).toBeChecked();
  await expect(packed).toBeFocused();

  // A number that is half typed is not yet a filter, and must not be wiped.
  await header(page, 'total').getByTestId('filter-button').click();
  await page.getByTestId('filter-to').pressSequentially('-');
  await set({ total: { from: -9 } });
  await page.keyboard.type('5');
  await expect(page.getByTestId('filter-from')).toHaveValue('-9');
  await expect(page.getByTestId('filter-to')).toHaveValue('-5');
});

test('a sorted column that the application takes away no longer counts', async ({ page }) => {
  await mount(page, { columns: [{ field: 'customer', header: 'Customer' }, { field: 'country', header: 'Country' }] });
  await sortBy(page, 'country');
  await sortBy(page, 'customer', { modifiers: ['Shift'] });
  await page.locator('data-table').evaluate((t: any) => (t.columns = t.columns.filter((c: any) => c.field !== 'country')));
  await expect(header(page, 'customer')).toHaveText('Customer');
  await sortBy(page, 'customer');
  await expect(header(page, 'customer')).toHaveAttribute('aria-sort', 'descending');
});

test('a sorted nested column that the application takes away no longer counts', async ({ page }) => {
  await mount(page, { rows: allOrders.slice(0, 6) });
  await page.locator('[data-row-id="ORD-00002"] [data-testid="open-button"]').click();
  await sortBy(page, 'carrier', {}, 1);
  await sortBy(page, 'sent', { modifiers: ['Shift'] }, 1);
  await page.locator('data-table').evaluate((t: any) => (t.nested = { ...t.nested, columns: t.nested.columns.filter((c: any) => c.field !== 'carrier') }));
  await expect(header(page, 'sent', 1)).toHaveText('Sent');
  await sortBy(page, 'sent', {}, 1);
  await expect(header(page, 'sent', 1)).toHaveAttribute('aria-sort', 'descending');
});

test('the table stores nothing', async ({ page }) => {
  await mount(page);
  await sortBy(page, 'total');
  await page.getByTestId('search').fill('berg');
  const stored = await page.evaluate(() => [localStorage.length, sessionStorage.length, document.cookie, location.href]);
  expect(stored).toEqual([0, 0, '', 'http://table.test/']);
});
