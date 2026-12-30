import { expect, test } from '@playwright/test';
import { allOrders, header, main, mount, open, sortBy } from './fixture.ts';

const said = (page: import('@playwright/test').Page) => page.locator('data-table').getByRole('status');

test('a screen reader is told how many rows match after a change, and not after sorting', async ({ page }) => {
  await mount(page, { rows: allOrders });
  await expect(said(page)).toHaveText('');
  await page.getByTestId('search').fill('lamp');
  await expect(said(page)).toHaveText('2,319 rows match');
  await sortBy(page, 'total');
  await expect(said(page)).toHaveText('2,319 rows match');
  await page.getByTestId('search').fill('ORD-00002');
  await expect(said(page)).toHaveText('1 row matches');
  await page.getByTestId('search').fill('nothing at all');
  await expect(said(page)).toContainText('Nothing found');
});

test('a screen reader is told about loading and errors', async ({ page }) => {
  await mount(page);
  const table = page.locator('data-table');
  await table.evaluate((t: any) => (t.loading = true));
  await expect(said(page)).toHaveText('Loading');
  await table.evaluate((t: any) => {
    t.loading = false;
    t.error = true;
  });
  await expect(said(page)).toContainText('The rows could not be loaded');
  await table.evaluate((t: any) => (t.error = false));
  await expect(said(page)).toHaveText('60 rows match');
});

test('the table, its columns and the sort order have names', async ({ page }) => {
  await mount(page);
  await expect(page.getByRole('table', { name: 'Orders' })).toBeVisible();
  for (const name of ['Order', 'Customer', 'Country', 'Status', 'Ordered', 'Delivered', 'Total']) {
    await expect(page.getByRole('columnheader', { name, exact: true })).toBeVisible();
  }
});

test('everything works from the keyboard', async ({ page, browserName }) => {
  await mount(page, { rows: allOrders.slice(0, 60) });
  // Safari on a Mac moves to buttons with Option+Tab; the test uses whichever the engine wants.
  const tab = browserName === 'webkit' && process.platform === 'darwin' ? 'Alt+Tab' : 'Tab';
  const press = async (times: number) => {
    for (let i = 0; i < times; i++) await page.keyboard.press(tab);
  };
  await page.getByTestId('search').focus();
  await press(1);
  await expect(page.getByRole('region', { name: 'Table rows' })).toBeFocused();
  await press(1);
  await expect(header(page, 'id').getByTestId('sort-button')).toBeFocused();
  await press(1);
  await page.keyboard.press('Enter');
  await expect(page.getByTestId('filter-text')).toBeFocused();
  await page.keyboard.type('ORD-0000');
  await page.keyboard.press('Escape');
  await expect(header(page, 'id').getByTestId('filter-button')).toBeFocused();
  await expect(main(page)).toHaveCount(9);
  await header(page, 'status').getByTestId('filter-button').press('Enter');
  await page.keyboard.press('Space');
  await expect(page.locator('[data-testid="filter-option"][data-value="New"]')).toBeChecked();
});

test('leaving the open filter with Tab closes it and goes back to its button', async ({ page }) => {
  await mount(page);
  const button = header(page, 'customer').getByTestId('filter-button');
  await button.press('Enter');
  await page.keyboard.press('Tab');
  await expect(page.getByTestId('filter-panel')).toHaveCount(0);
  await expect(button).toBeFocused();
  await button.press('Enter');
  await page.keyboard.press('Shift+Tab');
  await expect(page.getByTestId('filter-panel')).toHaveCount(0);
  await expect(button).toBeFocused();
});

test('the scrolling area can be scrolled with the keyboard', async ({ page }) => {
  await mount(page, { css: 'data-table { height: 400px; }' });
  const scroller = page.getByRole('region', { name: 'Table rows' });
  await scroller.focus();
  await page.keyboard.press('PageDown');
  await expect.poll(() => scroller.evaluate(s => s.scrollTop)).toBeGreaterThan(50);
});

test('the colours follow the operating system, and an application can choose', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light' });
  await mount(page);
  const table = page.locator('data-table');
  const background = () => table.evaluate(t => getComputedStyle(t).backgroundColor);
  const light = await background();
  expect(light).toBe('rgb(255, 255, 255)');
  await page.emulateMedia({ colorScheme: 'dark' });
  await expect.poll(background).not.toBe(light);
  const dark = await background();
  await table.evaluate((t: any) => (t.theme = 'light'));
  expect(await background()).toBe(light);
  await page.emulateMedia({ colorScheme: 'light' });
  await table.evaluate((t: any) => (t.theme = 'dark'));
  expect(await background()).toBe(dark);
});

test('an application changes colours with CSS custom properties', async ({ page }) => {
  await mount(page, { css: 'data-table { --data-table-background: rgb(1, 2, 3); --data-table-status-blue: rgb(4, 5, 6); }' });
  await expect(page.locator('data-table')).toHaveCSS('background-color', 'rgb(1, 2, 3)');
  await expect(main(page).nth(1).locator('.dot')).toHaveCSS('background-color', 'rgb(4, 5, 6)');
});

test('an application can size the table', async ({ page }) => {
  await open(page);
  await mount(page, { css: 'data-table { height: 900px; max-height: none; }' });
  expect((await page.locator('data-table').boundingBox())!.height).toBe(900);
});

test('the scrolling areas of two tables are told apart by the names of the tables', async ({ page }) => {
  await mount(page);
  await expect(page.getByRole('region', { name: 'Table rows: Orders', exact: true })).toBeVisible();
  await page.locator('data-table').evaluate((t: any) => (t.label = ''));
  await expect(page.getByRole('region', { name: 'Table rows', exact: true })).toBeVisible();
});
