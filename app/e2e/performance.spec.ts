// The four limits of TASK.md, on each demo with all 10,000 orders in the browser.
import { expect, test, type Page } from '@playwright/test';
import { createLocalSource } from '../packages/table/src/model/local-source.js';
import type { Column, NestedTable, PageSize, TableQuery } from '../packages/table/src/types.js';
import { columns, nested } from '../site/shared/orders.js';
import { readOrders, type Order } from './support/orders.js';
import { openSlowDemo, timeUntil, type Action, type Demo } from './support/perf.js';

const PAGE_SIZE = '[data-testid="page-size"]';
const SEARCH = '[data-testid="search"]';
const sortButton = (field: string) => `[data-field="${field}"] [data-testid="sort-button"]`;
const orders = readOrders();
const source = createLocalSource(orders, columns as Column[], nested as NestedTable);

/** What the table should show for a query: worked out by the model the component itself uses. */
function shownFor(query: TableQuery) {
  const { rows, total, page } = source(query);
  const format = (n: number) => n.toLocaleString('en-US');
  return {
    first: (rows[0] as Order).id,
    info: `${format(page.start + 1)}–${format(page.end)} of ${format(total)}`,
  };
}

async function expectWithin(limit: number, what: string, run: () => Promise<number>): Promise<void> {
  const elapsed = await run();
  test.info().annotations.push({ type: what, description: `${Math.round(elapsed)} ms of ${limit}` });
  console.log(`${test.info().titlePath.at(-2)}: ${what}: ${Math.round(elapsed)} ms (at most ${limit})`);
  expect.soft(elapsed, what).toBeLessThanOrEqual(limit);
}

const openFilter = async (page: Page, field: string) => {
  await page.locator(`[data-field="${field}"] [data-testid="filter-button"]`).click();
  await expect(page.getByTestId('filter-panel')).toBeVisible();
};

/** Sorts by up to three columns, searches and filters; new rows have to be there within 300 ms. */
async function sortSearchAndFilter(page: Page, pageSize: PageSize): Promise<void> {
  let query: TableQuery = { search: '', filters: [], sort: [], page: 1, pageSize };
  const measure = async (what: string, action: Action, change: Partial<TableQuery>) => {
    query = { ...query, ...change };
    await expectWithin(300, `${what}, ${pageSize} rows a page`, () =>
      timeUntil(page, action, shownFor(query)),
    );
  };
  const up = (field: string) => ({ field, direction: 'ascending' as const });
  const lastShipped = orders.filter((order) => order.shipments.length > 0).at(-1);
  const shipment = lastShipped?.shipments[0]?.id as string;

  // The first search has to read the nested rows of every order.
  await measure('search for a nested row', { type: SEARCH, text: shipment }, { search: shipment });
  await measure('search cleared', { type: SEARCH, text: '' }, { search: '' });

  await measure('sort by one column', { click: sortButton('country') }, { sort: [up('country')] });
  await measure(
    'sort by two columns',
    { click: sortButton('status'), shift: true },
    { sort: [up('country'), up('status')] },
  );
  await measure(
    'sort by three columns',
    { click: sortButton('total'), shift: true },
    { sort: [up('country'), up('status'), up('total')] },
  );
  await measure(
    'sort, first of three reversed',
    { click: sortButton('country'), shift: true },
    { sort: [{ field: 'country', direction: 'descending' }, up('status'), up('total')] },
  );

  await measure('search in nested rows, many hits', { type: SEARCH, text: 'lamp' }, { search: 'lamp' });

  await openFilter(page, 'customer');
  const text = { field: 'customer', type: 'text' as const, text: 'berg' };
  await measure('text filter', { type: '[data-testid="filter-text"]', text: 'berg' }, { filters: [text] });
  await page.keyboard.press('Escape');

  await openFilter(page, 'status');
  const status = { field: 'status', type: 'choices' as const, values: ['Returned'] };
  await measure(
    'choice filter',
    { click: '[data-testid="filter-option"][data-value="Returned"]' },
    { filters: [text, status] },
  );
  await page.keyboard.press('Escape');

  await openFilter(page, 'total');
  const total = { field: 'total', type: 'range' as const, from: 20000, to: null };
  await measure(
    'range filter',
    { type: '[data-testid="filter-from"]', text: '20000' },
    { filters: [text, status, total] },
  );
  await page.keyboard.press('Escape');

  await measure(
    'all filters cleared',
    { click: '[data-testid="filter-clear"]' },
    { search: '', filters: [] },
  );
}

for (const demo of ['html', 'react', 'blazor'] as const satisfies readonly Demo[]) {
  test.describe(`/demo/${demo}`, () => {
    test('new rows after sorting, searching and filtering, 25 rows a page', async ({ page }) => {
      await openSlowDemo(page, demo);
      await sortSearchAndFilter(page, 25);
    });

    test('all 10,000 rows on one page', async ({ page }) => {
      await openSlowDemo(page, demo);
      // A sort first, so that the change of page size shows in the first row too.
      await page.locator(sortButton('total')).click();
      const sorted: TableQuery = {
        search: '',
        filters: [],
        sort: [{ field: 'total', direction: 'ascending' }],
        page: 1,
        pageSize: 'all',
      };
      await expectWithin(500, 'change to all rows on one page', () =>
        timeUntil(page, { select: PAGE_SIZE, value: 'all' }, shownFor(sorted)),
      );
      await expect(page.locator('table').first()).toHaveAttribute('aria-rowcount', '10001');

      const rows = source(sorted).rows as Order[];
      for (const index of [5000, 9999 - 20, 100, 7321]) {
        await expectWithin(200, `jump to row ${index}`, () =>
          timeUntil(page, { scroll: index * 40 }, { first: rows[index]?.id as string }),
        );
      }

      // Back to the original order, for the same steps as with 25 rows a page.
      await page.locator(sortButton('total')).click();
      await page.locator(sortButton('total')).click();
      await expect(page.locator('[data-testid="header"][aria-sort]')).toHaveCount(0);
      await sortSearchAndFilter(page, 'all');
    });
  });
}
