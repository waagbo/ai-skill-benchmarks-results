import { expect, test, type Page } from '@playwright/test';

declare global {
  interface Window {
    rowTransfers: number;
  }
}

/** Counts how often the rows are given to the element from now on. */
async function countRowTransfers(page: Page): Promise<void> {
  await page.locator('data-table').evaluate((element) => {
    window.rowTransfers = 0;
    const property = Object.getOwnPropertyDescriptor(Object.getPrototypeOf(element), 'rows');
    Object.defineProperty(element, 'rows', {
      configurable: true,
      get: () => property?.get?.call(element),
      set: (value) => {
        window.rowTransfers++;
        property?.set?.call(element, value);
      },
    });
  });
}

test('does not send the rows again when the application renders again', async ({ page }) => {
  await page.goto('/demo/blazor');
  await expect(page.getByTestId('row')).toHaveCount(25);
  await countRowTransfers(page);

  // The demo binds the query, so each of these renders the page again.
  await page.locator('[data-field="total"] [data-testid="sort-button"]').click();
  await page.getByTestId('page-next').click();
  await page.locator('[data-testid="open-button"]').first().click();
  await page.getByTestId('search').fill('berg');
  await expect(page.getByTestId('page-info')).toContainText('1–25 of');
  await page.waitForTimeout(300);

  expect(await page.evaluate(() => window.rowTransfers)).toBe(0);
});

test('gets pages from the server through the data provider with ?source=server', async ({ page }) => {
  let fileRequested = false;
  page.on('request', (request) => (fileRequested ||= request.url().includes('orders.json')));
  await page.goto('/demo/blazor?source=server');
  await expect(page.getByTestId('page-info')).toHaveText('1–25 of 10,000');

  await page.getByTestId('page-size').selectOption('10');
  await page.getByTestId('page-next').click();
  await expect(page.getByTestId('row').first()).toHaveAttribute('data-row-id', 'ORD-00011');
  await page.getByTestId('search').fill('shp-00002-1');
  await expect(page.getByTestId('page-info')).toHaveText('1–1 of 1');
  await page.getByTestId('open-button').click();
  await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveCount(3);
  expect(fileRequested).toBe(false);
});

test('cancels the request of a provider that is no longer wanted', async ({ page }) => {
  const cancelled: string[] = [];
  page.on('requestfailed', (request) => cancelled.push(request.failure()?.errorText ?? ''));
  let hold = false;
  await page.route('**/api/orders/query', async (route) => {
    if (!hold) return route.continue();
    hold = false;
    await new Promise((resolve) => setTimeout(resolve, 3000));
    await route.continue().catch(() => undefined);
  });
  await page.goto('/demo/blazor?source=server');
  await expect(page.getByTestId('row')).toHaveCount(25);

  hold = true;
  await page.getByTestId('page-next').click();
  await page.waitForTimeout(200);
  await page.getByTestId('page-next').click();

  await expect(page.getByTestId('row').first()).toHaveAttribute('data-row-id', 'ORD-00051');
  // Each browser words it in its own way.
  await expect.poll(() => cancelled).toContainEqual(expect.stringMatching(/ABORTED|cancelled/));
});

test('shows an error when the provider fails, and tries again', async ({ page }) => {
  let reachable = false;
  await page.route('**/api/orders/query', (route) =>
    reachable ? route.continue() : route.fulfill({ status: 500 }),
  );
  await page.goto('/demo/blazor?source=server');

  await expect(page.getByTestId('table-error')).toBeVisible();
  reachable = true;
  await page.getByTestId('table-retry').click();
  await expect(page.getByTestId('row')).toHaveCount(25);
});

for (const source of ['browser', 'server']) {
  test(`filters with the query bound to the application, ?source=${source}`, async ({ page }) => {
    await page.goto(`/demo/blazor?source=${source}`);
    await expect(page.getByTestId('row')).toHaveCount(25);
    const open = (field: string) =>
      page.locator(`[data-testid="header"][data-field="${field}"] [data-testid="filter-button"]`).click();

    await open('status');
    await page.locator('[data-testid="filter-option"][data-value="New"]').click();
    await open('customer');
    await page.getByTestId('filter-text').fill('berg');
    await open('total');
    await page.getByTestId('filter-from').fill('100');
    await open('ordered');
    await page.getByTestId('filter-to').fill('2026-12-31');

    await expect(page.getByRole('listitem')).toHaveText([
      'Status: New',
      'Customer: “berg”',
      'Total: from 100.00',
      'Ordered: to 31 Dec 2026',
    ]);
    await expect(page.getByTestId('table-error')).toHaveCount(0);
    await expect(page.getByTestId('cell').nth(3)).toHaveText('New');
  });
}
