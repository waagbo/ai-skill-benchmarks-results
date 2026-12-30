// The search field. The expected orders were worked out from data/orders.json apart from the table.
import { expect, test } from '@playwright/test';

for (const demo of ['html', 'react', 'blazor']) {
  test(`the ${demo} demo searches the orders and what is in them, with both sources`, async ({ page }) => {
    for (const source of ['browser', 'server']) {
      await page.goto(`/demo/${demo}?source=${source}`);
      const info = page.getByTestId('page-info');
      const rows = page.getByTestId('row');
      await expect(info).toHaveText('1–25 of 10,000');

      // Only an item of each order has the text, and no row opens to show it.
      await page.getByTestId('search').pressSequentially('desk LAMP');
      await expect(info).toHaveText('1–25 of 2,319');
      await expect(info).toHaveAttribute('data-total', '2319');
      await expect(rows).toHaveCount(25);
      await expect(rows.first()).toHaveAttribute('data-row-id', 'ORD-00005');
      await expect(page.locator('[data-testid=row][data-level="1"]')).toHaveCount(0);
    }
  });
}

test('a search shows the first page, with open rows still open and all of their Nested tables', async ({ page }) => {
  await page.goto('/demo/html');
  const search = page.getByRole('searchbox', { name: 'Search' });
  const info = page.getByTestId('page-info');
  const order = page.locator('[data-testid=row][data-row-id=ORD-00005]');
  const shipments = page.locator('[data-testid=row][data-level="1"]');
  const items = page.locator('[data-testid=row][data-level="2"]');
  await order.getByTestId('open-button').click();
  await expect(shipments).toHaveCount(3);
  await page.getByTestId('page-next').click();
  await expect(info).toHaveText('26–50 of 10,000');

  await search.fill('desk lamp');
  await expect(info).toHaveText('1–25 of 2,319');
  await expect(search).toBeFocused();
  // The number of matches is announced, as the page information is a live region.
  await expect(info).toHaveAttribute('aria-live', 'polite');
  await expect(order.getByTestId('open-button')).toHaveAttribute('aria-expanded', 'true');
  await expect(shipments).toHaveCount(3);
  // Opened during the search: all three items, though one has the text.
  await shipments.nth(2).getByTestId('open-button').click();
  await expect(items).toHaveCount(3);

  // A space at an end makes no new search, so the page stays.
  await page.getByTestId('page-next').click();
  await search.press('End');
  await search.press('Space');
  await expect(search).toHaveValue('desk lamp ');
  await expect(info).toHaveText('26–50 of 2,319');

  await search.fill('zzz');
  await expect(page.getByTestId('table-empty')).toContainText('Nothing found');
  await expect(page.getByRole('status')).toContainText('Nothing found');
  await expect(page.getByTestId('row')).toHaveCount(0);
  await expect(info).toHaveText('0–0 of 0');
  await expect(info).toHaveAttribute('data-total', '0');

  await search.fill('');
  await expect(page.getByTestId('table-empty')).toHaveCount(0);
  await expect(info).toHaveText('1–25 of 10,000');
  await expect(shipments).toHaveCount(3);
  await expect(items).toHaveCount(3);
});
