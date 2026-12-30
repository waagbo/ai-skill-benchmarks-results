import { expect, test, type Page } from '@playwright/test';
import { openTable } from './support/page.js';

/** Presses Tab until the element is focused; fails if it can't be reached. */
async function tabTo(page: Page, selector: string, key = 'Tab'): Promise<void> {
  const target = page.locator(selector).first();
  for (let press = 0; press < 200; press++) {
    if (await target.evaluate((element) => element.matches(':focus')).catch(() => false)) return;
    await page.keyboard.press(key);
  }
  throw new Error(`The keyboard does not reach ${selector}`);
}

const header = (field: string) => `[data-testid="header"][data-field="${field}"]`;

test('every action works with the keyboard alone', async ({ page }) => {
  await page.goto('/demo/html');
  await expect(page.getByTestId('row')).toHaveCount(25);
  const info = page.getByTestId('page-info');

  // Search.
  await tabTo(page, '[data-testid="search"]');
  await page.keyboard.type('berg');
  await expect(page.getByRole('status')).toContainText('results');

  // Sorting, by one column and then by two.
  await tabTo(page, `${header('customer')} [data-testid="sort-button"]`);
  await page.keyboard.press('Enter');
  await tabTo(page, `${header('total')} [data-testid="sort-button"]`);
  await page.keyboard.press('Shift+Space');
  await expect(page.locator('[data-testid="header"][aria-sort]')).toHaveCount(2);

  // The four kinds of filter.
  await tabTo(page, `${header('total')} [data-testid="filter-button"]`);
  await page.keyboard.press('Enter');
  await expect(page.getByTestId('filter-from')).toBeFocused();
  await page.keyboard.type('100');
  await page.keyboard.press('Tab');
  await page.keyboard.type('90000');
  await page.keyboard.press('Escape');
  await expect(page.locator(`${header('total')} [data-testid="filter-button"]`)).toBeFocused();

  await tabTo(page, `${header('ordered')} [data-testid="filter-button"]`, 'Shift+Tab');
  await page.keyboard.press('Space');
  // With slashes, which every browser takes in a date field.
  await page.keyboard.type('01/01/2026');
  await page.keyboard.press('Escape');

  await tabTo(page, `${header('status')} [data-testid="filter-button"]`, 'Shift+Tab');
  await page.keyboard.press('Enter');
  await page.keyboard.press('Space');
  await page.keyboard.press('Tab');
  await page.keyboard.press('Space');
  await page.keyboard.press('Escape');

  await tabTo(page, `${header('country')} [data-testid="filter-button"]`, 'Shift+Tab');
  await page.keyboard.press('Enter');
  await page.keyboard.type('land');
  await page.keyboard.press('Escape');
  await expect(page.getByRole('listitem')).toHaveCount(4);

  // Removing one filter, then all of them.
  await tabTo(page, 'button[aria-label^="Remove filter Status"]', 'Shift+Tab');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('listitem')).toHaveCount(3);
  await tabTo(page, '[data-testid="filter-clear"]');
  await page.keyboard.press('Enter');
  await expect(info).toHaveText('1–25 of 10,000');

  // Both levels of nested tables, and their sorting.
  await tabTo(page, '[data-testid="open-button"]');
  await page.keyboard.press('Enter');
  await tabTo(page, '[data-testid="header"][data-level="1"][data-field="weight"] button');
  await page.keyboard.press('Enter');
  await tabTo(page, '[data-testid="row"][data-level="1"] [data-testid="open-button"]');
  await page.keyboard.press('Space');
  await tabTo(page, '[data-testid="header"][data-level="2"][data-field="price"] button');
  await page.keyboard.press('Enter');
  await expect(page.locator('[data-testid="header"][aria-sort]:not([data-level="0"])')).toHaveCount(2);

  // Paging.
  await tabTo(page, '[data-testid="page-next"]');
  await page.keyboard.press('Enter');
  await expect(info).toHaveText('26–50 of 10,000');
  await tabTo(page, '[data-testid="page-last"]');
  await page.keyboard.press('Enter');
  await tabTo(page, '[data-testid="page-first"]', 'Shift+Tab');
  await page.keyboard.press('Enter');
  await expect(info).toHaveText('1–25 of 10,000');
  await tabTo(page, '[data-testid="page-size"]', 'Shift+Tab');
  await page.keyboard.press('ArrowDown');
  await expect(info).toHaveText('1–50 of 10,000');
});

test('scrolls with the keyboard also when the rows hold nothing to focus', async ({ page }) => {
  const rows = Array.from({ length: 500 }, (_, i) => ({ n: i }));
  await openTable(page, { columns: [{ field: 'n', header: 'N' }], rows, query: { pageSize: 100 } });

  // The headings are inside what scrolls, so the keys work from there.
  await page.getByTestId('sort-button').focus();
  await page.keyboard.press('PageDown');
  await expect
    .poll(() => page.locator('.viewport').evaluate((element) => element.scrollTop))
    .toBeGreaterThan(100);
});

test('does not hide the focused row under the headings', async ({ page }) => {
  await page.goto('/demo/html');
  const buttons = page.getByTestId('open-button');
  await expect(buttons.first()).toBeVisible();
  await buttons.last().focus();
  for (let press = 0; press < 30; press++) {
    await page.keyboard.press('Shift+Tab');
    const hidden = await page.locator('.viewport').evaluate((viewport) => {
      const focused = (viewport.getRootNode() as ShadowRoot).activeElement;
      if (!focused?.matches('[data-testid="open-button"]')) return false;
      const header = viewport.querySelector('thead th')?.getBoundingClientRect();
      return focused.getBoundingClientRect().top < (header?.bottom ?? 0);
    });
    expect(hidden).toBe(false);
  }
});

test('tries again after an error with the keyboard alone', async ({ page }) => {
  let failing = true;
  await page.route('**/api/orders/query', async (route) =>
    failing ? route.fulfill({ status: 500 }) : route.continue(),
  );
  await page.goto('/demo/html?source=server');
  await expect(page.getByTestId('table-error')).toBeVisible();

  failing = false;
  await tabTo(page, '[data-testid="table-retry"]');
  await page.keyboard.press('Enter');

  await expect(page.getByTestId('row')).toHaveCount(25);
  // The button is gone, so the focus has moved to the search field.
  await expect(page.getByTestId('search')).toBeFocused();
});
