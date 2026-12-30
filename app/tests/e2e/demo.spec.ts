// The three demos against the running demo site, each with both data sources.
import { expect, test, type Page } from '@playwright/test';
import { RowIndex } from '../../packages/data-table/src/query.ts';
import type { View } from '../../packages/data-table/src/types.ts';
import { columns, nested } from '../../demo/shared/columns.ts';
import { allOrders, header, ids, main } from './fixture.ts';

const index = new RowIndex(allOrders, columns, nested);
const expected = (view: Partial<View>, start = 0, end = 25) =>
  index.query({ search: '', filters: {}, sort: [], page: 1, pageSize: 25, ...view }).slice(start, end).map(o => o.id);

/** Errors that the page logs or throws, among them what the content security policy blocks. */
function problems(page: Page) {
  const list: string[] = [];
  page.on('pageerror', error => list.push(error.message));
  page.on('console', message => {
    if (message.type() === 'error') list.push(message.text());
  });
  return list;
}

const info = (page: Page) => page.getByTestId('page-info');
// Blazor WebAssembly has a runtime to start before it shows anything.
const ready = (page: Page) => expect(info(page)).toHaveText('1–25 of 10,000', { timeout: 30_000 });

for (const demo of ['html', 'react', 'blazor']) {
  for (const source of ['browser', 'server']) {
    test.describe(`/demo/${demo} with rows ${source === 'browser' ? 'in the browser' : 'from the server'}`, () => {
      const address = `/demo/${demo}?source=${source}`;
      const api = source === 'browser' ? '**/api/orders' : '**/api/orders/query';

      test('shows the first 25 of 10,000 orders, sorts them by Total and goes on a page', async ({ page }) => {
        const errors = problems(page);
        await page.goto(address);
        await ready(page);
        expect(await ids(page)).toEqual(expected({}));
        await header(page, 'total').getByTestId('sort-button').click();
        await page.getByTestId('page-next').click();
        await expect(info(page)).toHaveText('26–50 of 10,000');
        await expect(main(page)).toHaveCount(25);
        expect(await ids(page)).toEqual(expected({ sort: [{ field: 'total', direction: 'asc' }] }, 25, 50));
        expect(errors).toEqual([]);
      });

      test('shows the view of reference/table.png and opens both levels', async ({ page }) => {
        const errors = problems(page);
        await page.goto(address);
        await ready(page);
        await page.getByTestId('search').fill('berg');
        await header(page, 'status').getByTestId('filter-button').click();
        await page.locator('[data-testid="filter-option"][data-value="Shipped"]').click();
        await page.locator('[data-testid="filter-option"][data-value="Delivered"]').click();
        await header(page, 'total').getByTestId('filter-button').click();
        await page.getByTestId('filter-from').fill('5000');
        await page.getByTestId('filter-to').fill('20000');
        await page.keyboard.press('Escape');
        await header(page, 'total').getByTestId('sort-button').click();
        await header(page, 'total').getByTestId('sort-button').click();
        await expect(info(page)).toHaveText('1–25 of 246');
        await expect(main(page).first()).toHaveAttribute('data-row-id', 'ORD-06499');
        await expect(main(page).first().getByTestId('cell')).toHaveText(['ORD-06499', 'Berg Garden', 'Poland', 'Shipped', '13 Mar 2026', '–', '19,974.00']);
        await main(page).first().getByTestId('open-button').click();
        await page.locator('[data-testid="row"][data-level="1"]').first().getByTestId('open-button').click();
        await expect(page.locator('[data-testid="row"][data-level="2"]').first()).toBeVisible();
        expect(errors).toEqual([]);
      });

      test('shows loading and then an error, and tries again', async ({ page }) => {
        let fail = true;
        let release!: () => void;
        const held = new Promise<void>(done => (release = done));
        await page.route(api, async route => {
          if (!fail) return route.continue();
          await held;
          return route.fulfill({ status: 500, body: '{}' });
        });
        await page.goto(address);
        await expect(page.getByTestId('table-loading')).toBeVisible({ timeout: 30_000 });
        release();
        await expect(page.getByTestId('table-error')).toBeVisible();
        fail = false;
        await page.getByTestId('table-retry').click();
        await ready(page);
      });
    });
  }

  test(`/demo/${demo} has its heading and table in a main landmark`, async ({ page }) => {
    await page.goto(`/demo/${demo}`);
    await ready(page);
    await expect(page.getByRole('main').getByRole('heading', { name: 'Orders' })).toBeVisible();
    await expect(page.getByRole('main').getByRole('table', { name: 'Orders' })).toBeVisible();
  });

  test(`/demo/${demo} without a source has the rows in the browser`, async ({ page }) => {
    const requests: string[] = [];
    page.on('request', request => requests.push(new URL(request.url()).pathname));
    await page.goto(`/demo/${demo}`);
    await ready(page);
    expect(requests).toContain('/api/orders');
    expect(requests).not.toContain('/api/orders/query');
  });
}

test('no heading of the orders is cut off on a laptop screen', async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 800 });
  await page.goto('/demo/html');
  await ready(page);
  await header(page, 'delivered').getByTestId('sort-button').click();
  const cut = await page.locator('.sort .name').evaluateAll(names => names.filter(n => n.scrollWidth > n.clientWidth).map(n => n.textContent));
  expect(cut).toEqual([]);
});
