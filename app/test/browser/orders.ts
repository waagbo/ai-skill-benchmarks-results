// What every demo shows at the start, and that it can page on. The values are those in reference/documentation.png.
import { expect, type Locator, type Page } from '@playwright/test';

/** `page` is the page, or the part of it that holds the table. */
export async function expectFirstPageOfOrders(page: Page | Locator) {
  const rows = page.getByTestId('row');
  await expect(rows).toHaveCount(25);
  await expect(page.getByTestId('header')).toHaveText(['Order', 'Customer', 'Country', 'Status', 'Ordered', 'Delivered', 'Total']);
  await expect(page.getByTestId('header').first()).toHaveAttribute('data-field', 'id');
  await expect(page.getByTestId('header').first()).toHaveAttribute('data-level', '0');
  await expect(rows.first()).toHaveAttribute('data-level', '0');
  await expect(rows.first()).toHaveAttribute('data-row-id', 'ORD-00001');
  await expect(rows.last()).toHaveAttribute('data-row-id', 'ORD-00025');

  const cells = (row: number) => rows.nth(row).getByTestId('cell');
  await expect(cells(0)).toHaveText(['ORD-00001', 'Berg Books', 'Poland', 'Packed', '18 Jul 2026', '–', '5,888.00']);
  await expect(cells(4)).toHaveText(['ORD-00005', 'Åsgård Bikes', 'Iceland', 'Delivered', '9 May 2026', '28 May 2026', '23,056.50']);
  await expect(cells(6).nth(1)).toHaveText('Fish <b>&</b> Chips');
  await expect(cells(0).last()).toHaveAttribute('data-field', 'total');
  await expect(page.getByTestId('table-loading')).toHaveCount(0);
  await expect(page.getByTestId('table-empty')).toHaveCount(0);

  await expect(page.getByTestId('page-info')).toHaveText('1–25 of 10,000');
  await expect(page.getByTestId('page-info')).toHaveAttribute('data-total', '10000');
  await page.getByTestId('page-next').click();
  await expect(rows.first()).toHaveAttribute('data-row-id', 'ORD-00026');
}
