import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { filterButton, open, row, rows } from './helpers.ts';

async function check(page: Page, state: string): Promise<void> {
  const { violations } = await new AxeBuilder({ page }).analyze();
  const found = violations.map((violation) => `${violation.id}: ${violation.nodes.map((node) => node.target.join(' ')).slice(0, 3).join(', ')}`);
  expect.soft(found, state).toEqual([]);
}

test('the table has no violations that axe can find', async ({ page }) => {
  await open(page, 'html', 'browser');
  await check(page, 'at the start');

  for (const field of ['customer', 'status', 'ordered', 'total']) {
    await filterButton(page, field).click();
    await check(page, `filter of ${field}`);
    await page.keyboard.press('Escape');
  }
  await row(page, 'ORD-00002').getByTestId('open-button').click();
  await row(page, 'SHP-00002-1').getByTestId('open-button').click();
  await check(page, 'nested tables');

  await page.getByTestId('page-size').selectOption('all');
  await check(page, 'all rows');

  await page.getByTestId('search').fill('berg');
  await check(page, 'with a search');
  await page.getByTestId('search').fill('xyz');
  await check(page, 'nothing found');

  await page.route('**/api/orders', (route) => route.abort());
  await page.goto('/demo/html?source=server');
  await expect(page.getByTestId('table-error')).toBeVisible();
  await check(page, 'error');
});

test('the documentation has no violations that axe can find', async ({ page }) => {
  await page.goto('/');
  await expect(rows(page).first()).toBeVisible();
  await expect(page.locator('#from-source [data-testid=row]').first()).toBeVisible();
  await check(page, 'documentation');
});

test('tells screen readers what a change led to', async ({ page }) => {
  await open(page, 'html', 'browser');
  const status = page.locator('data-table [role=status]');
  await page.getByTestId('search').fill('berg');
  await expect(status).toHaveText(/^Rows 1 to 25 of [\d,]+$/);
  await page.locator('[data-testid=header][data-field=total] [data-testid=sort-button]').click();
  await expect(status).toHaveText(/^Sorted by Total, ascending\. Rows 1 to 25 of/);
  await page.getByTestId('search').fill('xyz');
  await expect(status).toHaveText('Nothing found');
});

test('tells screen readers about the sorting of nested tables and about long waits', async ({ page }) => {
  await open(page, 'html', 'browser');
  const status = page.locator('data-table [role=status]');
  await row(page, 'ORD-00002').getByTestId('open-button').click();
  await page.locator('[data-testid=header][data-level="1"][data-field=weight] [data-testid=sort-button]').click();
  await expect(status).toHaveText('Shipments of ORD-00002: Sorted by Weight (kg), ascending.');

  await open(page, 'html', 'server');
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route('**/api/orders', async (route) => {
    await held;
    await route.continue();
  });
  await page.getByTestId('page-next').click();
  await expect(status).toHaveText('Loading');
  release();
  await expect(status).toHaveText('Rows 26 to 50 of 10,000');
});
