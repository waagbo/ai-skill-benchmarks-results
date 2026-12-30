/** Automatic accessibility checks (axe) of each state of the table, and of the documentation. */
import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { demos, filterButton, open, openButton, rows } from './table.ts';

async function expectNoViolations(page: Page): Promise<void> {
  const { violations } = await new AxeBuilder({ page }).analyze();
  expect(violations.map((found) => `${found.id}: ${found.help} (${found.nodes[0]?.target})`)).toEqual([]);
}

for (const demo of demos) {
  test(`${demo}: the table, with nested tables and an active filter`, async ({ page }) => {
    await open(page, demo, 'browser');
    await openButton(page, 'ORD-00002').click();
    await openButton(page, 'SHP-00002-1').click();
    await expect(rows(page, 2)).toHaveCount(2);
    await page.getByTestId('search').fill('o');
    await expectNoViolations(page);
  });
}

test('each kind of filter', async ({ page }) => {
  await open(page, 'html', 'browser');
  for (const field of ['customer', 'status', 'ordered', 'total']) {
    await filterButton(page, field).click();
    await expect(page.getByTestId('filter-panel')).toBeVisible();
    await expectNoViolations(page);
    await page.keyboard.press('Escape');
  }
});

test('a long page', async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('all');
  await expectNoViolations(page);
});

test('nothing found, loading and error', async ({ page }) => {
  await open(page, 'html', 'server');
  await page.getByTestId('search').fill('xyz');
  await expect(page.getByTestId('table-empty')).toBeVisible();
  await expectNoViolations(page);

  await page.route('**/api/orders', () => {});
  await page.getByTestId('search').fill('xy');
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await expectNoViolations(page);

  await page.unroute('**/api/orders');
  await page.route('**/api/orders', (route) => route.abort());
  await page.getByTestId('search').fill('x');
  await expect(page.getByTestId('table-error')).toBeVisible();
  await expectNoViolations(page);
});

test('the documentation page', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('#example-server [data-testid="row"]').first()).toBeVisible();
  await expect(page.locator('#example-orders [data-testid="row"]').first()).toBeVisible();
  await expectNoViolations(page);
});
