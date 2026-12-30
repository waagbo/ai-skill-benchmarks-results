import { expect, test, type Page } from '@playwright/test';
import { allOrders, main, mount, sortBy } from './fixture.ts';

const scroller = (page: Page) => page.getByRole('region', { name: 'Table rows' });
const row = (page: Page, id: string) => page.locator(`[data-testid="row"][data-row-id="${id}"]`);
const scrollTo = (page: Page, share: number) => scroller(page).evaluate((s, share) => (s.scrollTop = (s.scrollHeight - s.clientHeight) * share), share);
const all = (page: Page) => mount(page, { rows: allOrders, view: { pageSize: 'all' }, css: 'data-table { height: 600px; }' });

test('with all rows on one page only the rows near view are drawn', async ({ page }) => {
  await all(page);
  await expect(page.getByTestId('page-info')).toHaveText('1–10,000 of 10,000');
  await expect(row(page, 'ORD-00001')).toBeVisible();
  expect(await main(page).count()).toBeLessThan(60);
  await expect(page.getByRole('table')).toHaveAttribute('aria-rowcount', '10001');
  await scrollTo(page, 0.5);
  await expect(row(page, 'ORD-05000')).toBeInViewport();
  await expect(row(page, 'ORD-05000')).toHaveAttribute('aria-rowindex', '5001');
  await scrollTo(page, 1);
  await expect(row(page, 'ORD-10000')).toBeInViewport();
  await scrollTo(page, 0);
  await expect(row(page, 'ORD-00001')).toBeInViewport();
});

test('a page of up to 100 rows has all its rows in the document', async ({ page }) => {
  await mount(page, { rows: allOrders, view: { pageSize: 100 } });
  await expect(main(page)).toHaveCount(100);
});

test('an open row keeps its place and height while scrolling far away and back', async ({ page }) => {
  await all(page);
  await row(page, 'ORD-00002').getByTestId('open-button').click();
  await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveCount(3);
  const height = await scroller(page).evaluate(s => s.scrollHeight);
  await scrollTo(page, 0.5);
  await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveCount(0);
  expect(await scroller(page).evaluate(s => s.scrollHeight)).toBe(height);
  await scrollTo(page, 1);
  await expect(row(page, 'ORD-10000')).toBeInViewport();
  await scrollTo(page, 0);
  await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveCount(3);
});

test('sorting all rows starts at the top', async ({ page }) => {
  await all(page);
  await scrollTo(page, 0.5);
  await sortBy(page, 'total');
  await expect.poll(() => scroller(page).evaluate(s => s.scrollTop)).toBe(0);
  await expect(main(page).first()).toBeInViewport();
});

test('Tab goes on from open button to open button through rows that were not drawn yet', async ({ page }) => {
  await all(page);
  const focused = () => page.locator('data-table').evaluate(t => t.shadowRoot!.activeElement?.closest('tr')?.dataset.rowId ?? '');
  await row(page, 'ORD-00002').getByTestId('open-button').focus();
  for (let i = 0; i < 60; i++) await page.keyboard.press('Tab');
  expect(Number((await focused()).slice(4))).toBeGreaterThan(70);
});

test('rows that the application replaces leave the user where they were', async ({ page }) => {
  await all(page);
  await scrollTo(page, 0.5);
  await expect(row(page, 'ORD-05000')).toBeInViewport();
  await page.locator('[data-testid="open-button"]').nth(12).focus();
  // Focusing may scroll: read which row has the focus, rather than which was asked for.
  const id = await page.locator('data-table').evaluate(t => t.shadowRoot!.activeElement!.closest('tr')!.dataset.rowId!);
  const top = await scroller(page).evaluate(s => s.scrollTop);
  await page.locator('data-table').evaluate((t: any) => (t.rows = structuredClone(t.rows)));
  await expect(row(page, id).getByTestId('open-button')).toBeFocused();
  expect(await scroller(page).evaluate(s => s.scrollTop)).toBe(top);
  await expect(row(page, id)).toBeInViewport();
});

test('the focus stays on a sort button of a nested table when the rows are replaced', async ({ page }) => {
  await mount(page, { rows: allOrders.slice(0, 6) });
  await row(page, 'ORD-00002').getByTestId('open-button').click();
  const button = page.locator('[data-testid="header"][data-level="1"][data-field="carrier"] [data-testid="sort-button"]');
  await button.focus();
  await page.locator('data-table').evaluate((t: any) => (t.rows = structuredClone(t.rows)));
  await expect(button).toBeFocused();
});
