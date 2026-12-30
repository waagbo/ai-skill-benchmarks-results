import { expect, test } from '@playwright/test';

for (const demo of ['html', 'react', 'blazor']) {
  test(`/demo/${demo} shows the orders as they are in the file`, async ({ page }) => {
    await page.goto(`/demo/${demo}`);

    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Orders');
    await expect(page.getByTestId('row').first()).toHaveAttribute('data-row-id', 'ORD-00001');
    await expect(page.locator('[data-testid="header"][data-level="0"]')).toHaveText([
      'Order',
      'Customer',
      'Country',
      'Status',
      'Ordered',
      'Delivered',
      'Total',
    ]);
  });
}

test('serves the component as one module at /data-table.js', async ({ request }) => {
  const response = await request.get('/data-table.js');

  expect(response.ok()).toBe(true);
  expect(response.headers()['content-type']).toContain('javascript');
});

for (const demo of ['html', 'react', 'blazor']) {
  test(`/demo/${demo} gives the result of the reference and opens both levels`, async ({ page }) => {
    await page.goto(`/demo/${demo}`);
    const header = (field: string) => page.locator(`[data-testid="header"][data-field="${field}"]`);

    await page.getByTestId('search').fill('berg');
    await header('status').getByTestId('filter-button').click();
    await page.locator('[data-testid="filter-option"][data-value="Shipped"]').click();
    await page.locator('[data-testid="filter-option"][data-value="Delivered"]').click();
    await header('total').getByTestId('filter-button').click();
    await page.getByTestId('filter-from').fill('5000');
    await page.getByTestId('filter-to').fill('20000');
    await page.keyboard.press('Escape');
    await header('total').getByTestId('sort-button').click();
    await header('total').getByTestId('sort-button').click();

    await expect(page.getByTestId('page-info')).toHaveText('1–25 of 246');
    await expect(page.getByTestId('row').first()).toHaveAttribute('data-row-id', 'ORD-06499');
    await expect(page.getByRole('listitem')).toHaveText([
      'Status: Shipped, Delivered',
      'Total: 5,000.00 – 20,000.00',
    ]);

    await page.locator('[data-row-id="ORD-06499"] [data-testid="open-button"]').click();
    await page.locator('[data-row-id="SHP-06499-1"] [data-testid="open-button"]').click();
    await expect(page.locator('[data-testid="row"][data-row-id="ITM-06499-1-1"]')).toHaveAttribute(
      'data-level',
      '2',
    );

    await page.getByTestId('page-last').click();
    await expect(page.getByTestId('page-info')).toHaveText('226–246 of 246');
  });
}
