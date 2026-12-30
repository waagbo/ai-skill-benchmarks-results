import { expect, test, type Page } from '@playwright/test';
import { header, ids, main, mount, sortBy } from './fixture.ts';
// @ts-expect-error The data generator is plain JavaScript.
import { orders } from '../../data/generate.mjs';

const all = orders();
const panel = (page: Page) => page.getByTestId('filter-panel');
const chips = (page: Page) => page.locator('data-table .chip span');
const info = (page: Page) => page.getByTestId('page-info');
const openFilter = (page: Page, field: string) => header(page, field).getByTestId('filter-button').click();

test('search narrows the rows while typing', async ({ page }) => {
  await mount(page, { rows: all });
  await page.getByTestId('search').fill('lamp');
  await expect(info(page)).toHaveText('1–25 of 2,319');
  await expect(info(page)).toHaveAttribute('data-total', '2319');
  await expect(page.getByTestId('search')).toHaveAttribute('maxlength', '200');
  await expect(page.getByTestId('search')).toHaveAttribute('placeholder', 'Search');
});

test('search, filters and sort order give the view of reference/table.png', async ({ page }) => {
  await mount(page, { rows: all });
  await page.getByTestId('search').fill('berg');
  await openFilter(page, 'status');
  await page.locator('[data-testid="filter-option"][data-value="Delivered"]').click();
  await page.locator('[data-testid="filter-option"][data-value="Shipped"]').click();
  await openFilter(page, 'total');
  await page.getByTestId('filter-from').fill('5000');
  await page.getByTestId('filter-to').fill('20000');
  await sortBy(page, 'total');
  await sortBy(page, 'total');
  await expect(info(page)).toHaveText('1–25 of 246');
  await expect(main(page).first()).toHaveAttribute('data-row-id', 'ORD-06499');
  await expect(chips(page)).toHaveText(['Status: Shipped, Delivered', 'Total: 5,000.00 – 20,000.00']);
  for (const field of ['status', 'total']) await expect(header(page, field).getByTestId('filter-button')).toHaveClass(/active/);
  await expect(header(page, 'customer').getByTestId('filter-button')).not.toHaveClass(/active/);
});

test('a text filter applies as it is typed and shows as active', async ({ page }) => {
  await mount(page, { rows: all });
  await openFilter(page, 'customer');
  await expect(page.getByTestId('filter-text')).toBeFocused();
  await page.getByTestId('filter-text').pressSequentially('berg');
  await expect(page.getByTestId('filter-text')).toBeFocused();
  await expect(chips(page)).toHaveText(['Customer: “berg”']);
  await expect(main(page).first().locator('[data-field="customer"]')).toContainText(/berg/i);
});

test('a date range filters by its ends', async ({ page }) => {
  await mount(page, { rows: all });
  await openFilter(page, 'ordered');
  await page.getByTestId('filter-from').fill('2026-03-01');
  await page.getByTestId('filter-to').fill('2026-03-01');
  await expect(chips(page)).toHaveText(['Ordered: 1 Mar 2026 – 1 Mar 2026']);
  const dates = await main(page).locator('[data-field="ordered"]').allTextContents();
  expect(new Set(dates)).toEqual(new Set(['1 Mar 2026']));
});

test('one filter is open at a time, and Escape or a click outside closes it', async ({ page }) => {
  await mount(page);
  await expect(panel(page)).toHaveCount(0);
  await openFilter(page, 'customer');
  await openFilter(page, 'status');
  await expect(panel(page)).toHaveCount(1);
  await expect(page.getByTestId('filter-option')).toHaveCount(5);
  await page.keyboard.press('Escape');
  await expect(panel(page)).toHaveCount(0);
  await expect(header(page, 'status').getByTestId('filter-button')).toBeFocused();
  await openFilter(page, 'customer');
  await page.getByTestId('filter-text').fill('berg');
  await page.getByTestId('page-info').click();
  await expect(panel(page)).toHaveCount(0);
  await expect(chips(page)).toHaveText(['Customer: “berg”']);
  await openFilter(page, 'customer');
  await expect(page.getByTestId('filter-text')).toHaveValue('berg');
  await openFilter(page, 'customer');
  await expect(panel(page)).toHaveCount(0);
});

test('the open filter is not cut off and stays inside the window', async ({ page }) => {
  await mount(page);
  await openFilter(page, 'total');
  const box = (await panel(page).boundingBox())!;
  const viewport = page.viewportSize()!;
  expect(box.x).toBeGreaterThanOrEqual(0);
  expect(box.x + box.width).toBeLessThanOrEqual(viewport.width);
  await expect(page.getByTestId('filter-to')).toBeInViewport();
});

test('an active filter can be removed on its own, and all of them with the search at once', async ({ page }) => {
  await mount(page, { rows: all });
  await sortBy(page, 'total');
  await page.getByTestId('page-size').selectOption('50');
  await expect(page.getByTestId('filter-clear')).toBeHidden();
  await page.getByTestId('search').fill('berg');
  await expect(page.getByTestId('filter-clear')).toBeVisible();
  await expect(chips(page)).toHaveCount(0);
  await openFilter(page, 'customer');
  await page.getByTestId('filter-text').fill('sport');
  await openFilter(page, 'status');
  await page.locator('[data-testid="filter-option"][data-value="New"]').click();
  await page.keyboard.press('Escape');
  await page.getByRole('button', { name: 'Remove filter Status' }).click();
  await expect(chips(page)).toHaveText(['Customer: “sport”']);
  await expect(page.getByRole('button', { name: 'Remove filter Customer' })).toBeFocused();
  await page.getByTestId('filter-clear').click();
  await expect(chips(page)).toHaveCount(0);
  await expect(page.getByTestId('search')).toHaveValue('');
  await expect(page.getByTestId('search')).toBeFocused();
  await expect(info(page)).toHaveText('1–50 of 10,000');
  await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'ascending');
});

test('nothing found shows its own state', async ({ page }) => {
  await mount(page);
  await page.getByTestId('search').fill('xyz');
  await expect(page.getByTestId('table-empty')).toContainText('Nothing found');
  await expect(page.getByTestId('table-empty')).toContainText('No rows match the search and the filters.');
  await expect(info(page)).toHaveText('0–0 of 0');
  await expect(main(page)).toHaveCount(0);
  await page.getByTestId('search').fill('');
  await expect(page.getByTestId('table-empty')).toHaveCount(0);
  expect((await ids(page)).length).toBe(25);
});

test('one status given where a list goes is not shown as chosen', async ({ page }) => {
  await mount(page);
  await page.locator('data-table').evaluate((t: any) => (t.filters = { status: { values: 'New' } }));
  await openFilter(page, 'status');
  await expect(page.locator('[data-testid="filter-option"][data-value="New"]')).not.toBeChecked();
  await expect(chips(page)).toHaveCount(0);
  await expect(info(page)).toHaveText('1–25 of 60');
});
