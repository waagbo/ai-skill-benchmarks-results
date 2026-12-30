/** Loading, nothing found and errors, and answers that come late. */
import { expect, test, type Route } from '@playwright/test';
import { demos, expectRows, expectTotal, open, orders, rows, sortButton } from './table.ts';

const api = '**/api/orders';
const file = '**/data/orders.json';

for (const demo of demos) {
  test.describe(demo, () => {
    test('shows that it is loading, and no rows of an earlier query', async ({ page }) => {
      await open(page, demo, 'server');
      let release!: () => void;
      const held = new Promise<void>((resolve) => (release = resolve));
      await page.route(api, async (route) => {
        await held;
        await route.continue();
      });

      await page.getByTestId('page-next').click();
      await expect(page.getByTestId('table-loading')).toBeVisible();
      await expect(rows(page)).toHaveCount(0);
      // The number of matching rows still holds: only the page changed.
      await expect(page.getByTestId('page-info')).toHaveText('26–50 of 10,000');

      await page.getByTestId('search').fill('berg');
      await expect(page.getByTestId('page-info')).toHaveText('');
      await expect(page.getByTestId('page-info')).not.toHaveAttribute('data-total');

      release();
      await expect(rows(page).first()).toBeVisible();
      await expect(page.getByTestId('table-loading')).toHaveCount(0);
      await expect(page.getByTestId('page-info')).toContainText('1–25 of');
    });

    test('shows an error when the server cannot be reached, and tries again', async ({ page }) => {
      await open(page, demo, 'server');
      await page.route(api, (route) => route.abort('connectionrefused'));
      await page.getByTestId('page-next').click();
      await expect(page.getByTestId('table-error')).toBeVisible();
      await expect(rows(page)).toHaveCount(0);
      await expect(page.getByTestId('page-info')).toHaveText('26–50 of 10,000');

      await page.unroute(api);
      await page.getByTestId('table-retry').click();
      await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-00026');
      await expect(page.getByTestId('table-error')).toHaveCount(0);
    });

    test('shows an error when the server answers with one', async ({ page }) => {
      await page.route(api, (route) => route.fulfill({ status: 500 }));
      await page.goto(`/demo/${demo}?source=server`);
      await expect(page.getByTestId('table-error')).toBeVisible({ timeout: 30_000 });
      await page.unroute(api);
      await page.getByTestId('table-retry').click();
      await expectTotal(page, 10000);
    });

    test('never shows the answer to an earlier query', async ({ page }) => {
      await open(page, demo, 'server');
      const held: Route[] = [];
      await page.route(api, async (route) => {
        const body = route.request().postDataJSON() as { sort: { direction: string } | null };
        // Keep the answer to the ascending order until the descending one is shown.
        if (body.sort?.direction === 'asc') held.push(route);
        else await route.continue();
      });

      await sortButton(page, 'id').click();
      await expect.poll(() => held.length).toBe(1);
      await sortButton(page, 'id').click();
      await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-10000');

      await held[0]!.continue().catch(() => {});
      await page.waitForTimeout(500);
      await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-10000');
    });

    test('asks once after a user stops typing', async ({ page }) => {
      await open(page, demo, 'server');
      const searches: string[] = [];
      page.on('request', (request) => {
        if (request.url().endsWith('/api/orders')) searches.push(request.postDataJSON().search);
      });
      await page.getByTestId('search').pressSequentially('ord-00042', { delay: 30 });
      await expectRows(page, orders(42));
      expect(searches).toEqual(['ord-00042']);
    });

    test('in the browser, shows an error when the orders cannot be fetched', async ({ page }) => {
      await page.route(file, (route) => route.abort('connectionrefused'));
      await page.goto(`/demo/${demo}?source=browser`);
      await expect(page.getByTestId('table-error')).toBeVisible({ timeout: 30_000 });
      await page.unroute(file);
      await page.getByTestId('table-retry').click();
      await expectTotal(page, 10000);
      await expect(rows(page)).toHaveCount(25);
    });

    test('in the browser, shows that it is loading while the orders are fetched', async ({ page }) => {
      let release!: () => void;
      const held = new Promise<void>((resolve) => (release = resolve));
      await page.route(file, async (route) => {
        await held;
        await route.continue();
      });
      await page.goto(`/demo/${demo}?source=browser`);
      await expect(page.getByTestId('table-loading')).toBeVisible({ timeout: 30_000 });
      await expect(page.getByTestId('table-empty')).toHaveCount(0);
      release();
      await expectTotal(page, 10000);
    });
  });
}
