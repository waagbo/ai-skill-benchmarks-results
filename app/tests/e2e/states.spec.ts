// Loading, errors and retrying. What is shown always belongs to the current choices.
import { expect, test } from '@playwright/test';
import { column, DEMOS, expectTotal, filterButton, open, option, rows, sortButton } from './helpers.ts';

for (const demo of DEMOS) {
  test.describe(demo, () => {
    test('shows that the server cannot be reached, and tries again', async ({ page }) => {
      await open(page, demo, 'server');
      await page.route('**/api/orders', (route) => route.abort());
      await page.getByTestId('page-next').click();
      await expect(page.getByTestId('table-error')).toContainText('The rows could not be loaded');
      await expect(rows(page)).toHaveCount(0);
      await expect(page.getByTestId('table-loading')).toHaveCount(0);
      await expectTotal(page, 10000, '26–50 of 10,000');

      // The next try fails as well, and says so again.
      await page.getByTestId('table-retry').click();
      await expect(page.getByTestId('table-error')).toBeVisible();

      await page.unroute('**/api/orders');
      await page.getByTestId('table-retry').click();
      await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-00026');
      await expect(page.getByTestId('table-error')).toHaveCount(0);
    });

    test('treats an error answer as an error', async ({ page }) => {
      await page.route('**/api/orders', (route) => route.fulfill({ status: 500, body: 'no' }));
      await page.goto(`/demo/${demo}?source=server`);
      await expect(page.getByTestId('table-error')).toBeVisible();
      await page.unroute('**/api/orders');
      await page.getByTestId('table-retry').click();
      await expect(rows(page)).toHaveCount(25);
    });

    test('shows loading, and no rows of an earlier question', async ({ page }) => {
      await open(page, demo, 'server');
      let release = () => {};
      const held = new Promise<void>((resolve) => (release = resolve));
      await page.route('**/api/orders', async (route) => {
        await held;
        await route.continue();
      });
      await page.getByTestId('search').fill('berg');
      await expect(page.getByTestId('table-loading')).toBeVisible();
      await expect(rows(page)).toHaveCount(0);
      // The total of another search is not the total of this one.
      await expect(page.getByTestId('page-info')).not.toHaveAttribute('data-total');
      release();
      await expect(rows(page)).toHaveCount(25);
      await expect(page.getByTestId('table-loading')).toHaveCount(0);
    });

    test('ignores a slow answer to an earlier question', async ({ page }) => {
      await open(page, demo, 'server');
      let slowAnswered = false;
      await page.route('**/api/orders', async (route) => {
        const query = route.request().postDataJSON() as { search: string };
        if (query.search === 'aalto') {
          await new Promise((resolve) => setTimeout(resolve, 1500));
          slowAnswered = true;
          await route.continue().catch(() => {});
        } else await route.continue();
      });
      const slow = page.waitForRequest((request) => request.url().endsWith('/api/orders'));
      await page.getByTestId('search').fill('aalto');
      await slow;
      await page.getByTestId('search').fill('berg');
      await expect(rows(page)).toHaveCount(25);
      await expect.poll(() => slowAnswered).toBe(true);
      await page.waitForTimeout(500);
      expect((await column(page, 'customer')).every((name) => /berg/i.test(name))).toBe(true);
    });

    test('shows that the orders could not be fetched, and tries again', async ({ page }) => {
      await page.route('**/data/orders.json', (route) => route.abort());
      await page.goto(`/demo/${demo}`);
      await expect(page.getByTestId('table-error')).toBeVisible();
      await expect(rows(page)).toHaveCount(0);
      await page.unroute('**/data/orders.json');
      await page.getByTestId('table-retry').click();
      await expect(rows(page)).toHaveCount(25);
      await expectTotal(page, 10000);
    });

    test('gives the same rows from the server as in the browser for the same clicks', async ({ page }) => {
      const results: string[][] = [];
      for (const source of ['browser', 'server']) {
        await open(page, demo, source);
        await filterButton(page, 'status').click();
        await option(page, 'Returned').click();
        await option(page, 'New').click();
        await page.keyboard.press('Escape');
        await sortButton(page, 'delivered').click();
        await page.getByTestId('search').fill('ö');
        await page.getByTestId('page-next').and(page.locator(':enabled')).click();
        await expect(page.getByTestId('page-info')).toHaveText(/^26–50 of/);
        await expect(rows(page)).toHaveCount(25);
        results.push([(await page.getByTestId('page-info').textContent())!, ...(await rows(page).allTextContents())]);
      }
      expect(results[1]).toEqual(results[0]);
    });
  });
}
