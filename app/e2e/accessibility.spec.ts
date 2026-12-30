import { expect, test } from '@playwright/test';
import { violations } from './support/axe.js';

for (const colorScheme of ['light', 'dark'] as const) {
  test.describe(colorScheme, () => {
    test.use({ colorScheme });

    for (const demo of ['html', 'react', 'blazor']) {
      test(`/demo/${demo} has no violations with filters and nested tables open`, async ({ page }) => {
        await page.goto(`/demo/${demo}`);
        await expect(page.getByTestId('row')).toHaveCount(25);
        expect(await violations(page)).toEqual([]);

        await page.locator('[data-testid="open-button"]').first().click();
        await page.locator('[data-testid="row"][data-level="1"] [data-testid="open-button"]').first().click();
        await page.locator('[data-field="total"] [data-testid="sort-button"]').first().click();
        expect(await violations(page)).toEqual([]);

        for (const field of ['customer', 'status', 'ordered', 'total']) {
          await page.locator(`[data-field="${field}"] [data-testid="filter-button"]`).click();
          await expect(page.getByTestId('filter-panel')).toBeVisible();
          expect(await violations(page), field).toEqual([]);
        }
        await page.getByTestId('filter-from').fill('1');
        await page.keyboard.press('Escape');
        await expect(page.getByRole('listitem')).toHaveCount(1);
        expect(await violations(page), 'chips').toEqual([]);
      });
    }

    test('has no violations while loading, with nothing found and after an error', async ({ page }) => {
      let answer: 'never' | 'error' | 'empty' = 'never';
      await page.route('**/api/orders/query', async (route) => {
        if (answer === 'error') return route.fulfill({ status: 500 });
        if (answer === 'empty') return route.fulfill({ json: { rows: [], total: 0 } });
      });
      await page.goto('/demo/html?source=server');
      await expect(page.getByTestId('table-loading')).toBeVisible();
      expect(await violations(page), 'loading').toEqual([]);

      answer = 'error';
      await page.locator('data-table').evaluate((table) => (table as unknown as { reload(): void }).reload());
      await expect(page.getByTestId('table-error')).toBeVisible();
      expect(await violations(page), 'error').toEqual([]);

      answer = 'empty';
      await page.getByTestId('table-retry').click();
      await expect(page.getByTestId('table-empty')).toBeVisible();
      expect(await violations(page), 'empty').toEqual([]);
    });
  });
}

test('describes the table to a screen reader', async ({ page }) => {
  await page.goto('/demo/html');
  await expect(page.getByTestId('row')).toHaveCount(25);
  await page.locator('[data-field="total"] [data-testid="sort-button"]').click();
  const order = page.locator('[data-testid="row"][data-level="0"]').first();
  const id = await order.getAttribute('data-row-id');
  await order.getByTestId('open-button').click();

  await expect(page.getByRole('searchbox', { name: 'Search' })).toBeVisible();
  await expect(page.getByRole('table', { name: 'Orders', exact: true })).toBeVisible();
  // A column is named after its heading alone; the buttons in it have their own names.
  await expect(page.getByRole('columnheader', { name: 'Order', exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Filter Order', exact: true })).toBeVisible();
  await expect(page.getByRole('columnheader', { name: 'Total', exact: true })).toHaveAttribute(
    'aria-sort',
    'ascending',
  );
  await expect(order.getByRole('button')).toHaveAttribute('aria-expanded', 'true');
  await expect(page.getByRole('table', { name: `Shipments of ${id}` })).toBeVisible();
  await expect(page.getByRole('status')).toHaveText('10,000 results');
  await expect(page.getByRole('combobox', { name: 'Rows per page' })).toHaveValue('25');
});
