import { expect, test } from '@playwright/test';

const api = '**/api/orders/query';
const ordersFile = '**/orders.json';

for (const demo of ['html', 'react', 'blazor']) {
  test.describe(`/demo/${demo}`, () => {
    test('asks the server for one page at a time with ?source=server', async ({ page }) => {
      const asked: unknown[] = [];
      let fileRequested = false;
      page.on('request', (request) => {
        if (request.url().includes('/api/orders/query')) asked.push(request.postDataJSON());
        if (request.url().includes('orders.json')) fileRequested = true;
      });
      await page.goto(`/demo/${demo}?source=server`);
      await expect(page.getByTestId('page-info')).toHaveText('1–25 of 10,000');

      await page.getByTestId('page-next').click();
      await expect(page.getByTestId('row').first()).toHaveAttribute('data-row-id', 'ORD-00026');
      await page.getByTestId('search').pressSequentially('shp-00002-1', { delay: 40 });
      await expect(page.getByTestId('page-info')).toHaveText('1–1 of 1');
      await expect(page.getByTestId('row')).toHaveAttribute('data-row-id', 'ORD-00002');
      await page.getByTestId('open-button').click();
      await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveCount(3);

      expect(asked).toHaveLength(3);
      expect(fileRequested).toBe(false);
    });

    test('shows loading, and an error with a way to try again, when the server cannot be reached', async ({
      page,
    }) => {
      let reachable = false;
      await page.route(api, async (route) => {
        await new Promise((resolve) => setTimeout(resolve, 300));
        await (reachable ? route.continue() : route.abort());
      });
      await page.goto(`/demo/${demo}?source=server`);

      await expect(page.getByTestId('table-loading')).toBeVisible();
      await expect(page.getByTestId('table-error')).toBeVisible();
      reachable = true;
      await page.getByTestId('table-retry').click();
      await expect(page.getByTestId('table-loading')).toBeVisible();
      await expect(page.getByTestId('row')).toHaveCount(25);
    });

    test('shows the error state when the file of orders cannot be read', async ({ page }) => {
      await page.route(ordersFile, (route) =>
        route.fulfill({ contentType: 'application/json', body: 'not orders' }),
      );
      await page.goto(`/demo/${demo}?source=browser`);

      await expect(page.getByTestId('table-error')).toBeVisible();
    });

    test('shows the same states while the orders for the browser are fetched', async ({ page }) => {
      let reachable = false;
      await page.route(ordersFile, async (route) => {
        await new Promise((resolve) => setTimeout(resolve, 300));
        await (reachable ? route.continue() : route.fulfill({ status: 503 }));
      });
      await page.goto(`/demo/${demo}?source=browser`);

      await expect(page.getByTestId('table-loading')).toBeVisible();
      await expect(page.getByTestId('table-error')).toBeVisible();
      reachable = true;
      await page.getByTestId('table-retry').click();
      await expect(page.getByTestId('table-loading')).toBeVisible();
      await expect(page.getByTestId('row')).toHaveCount(25);
    });
  });
}
