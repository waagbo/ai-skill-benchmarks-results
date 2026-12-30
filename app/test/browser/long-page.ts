// All rows of the orders on one page, for the tests of long pages.
import { expect, type Page } from '@playwright/test';

export async function showAll(page: Page, address = '/demo/html') {
  await page.goto(address);
  await expect(page.getByTestId('page-info')).toHaveText('1–25 of 10,000');
  await page.getByTestId('page-size').selectOption('all');
  await expect(page.getByTestId('page-info')).toHaveText('1–10,000 of 10,000');
  // A Server source knows the total before it has the rows.
  await expect(page.getByTestId('table-loading')).toHaveCount(0);
}

/** Scrolls the rows to a share of the way down, from 0 to 1. */
export const jump = (page: Page, share: number) =>
  page.getByRole('region', { name: 'Rows' }).evaluate((area, share) => {
    area.scrollTop = share * (area.scrollHeight - area.clientHeight);
  }, share);
