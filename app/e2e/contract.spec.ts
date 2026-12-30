// The verification contract of TASK.md, on each demo with each source.
import { expect, test, type Page } from '@playwright/test';

const header = (page: Page, field: string, level = 0) =>
  page.locator(`[data-testid="header"][data-level="${level}"][data-field="${field}"]`);
const rows = (page: Page, level = 0) => page.locator(`[data-testid="row"][data-level="${level}"]`);

const tags = (page: Page, testid: string) =>
  page.getByTestId(testid).evaluateAll((elements) => elements.map((element) => element.tagName));

for (const demo of ['html', 'react', 'blazor']) {
  for (const source of ['browser', 'server']) {
    test(`/demo/${demo}?source=${source} keeps the verification contract`, async ({ page }) => {
      await page.goto(`/demo/${demo}?source=${source}`);
      const info = page.getByTestId('page-info');
      await expect(rows(page)).toHaveCount(25);
      await expect(info).toHaveText('1–25 of 10,000');
      await expect(info).toHaveAttribute('data-total', '10000');
      await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-00001');
      expect(await tags(page, 'search')).toEqual(['INPUT']);
      expect(await tags(page, 'page-size')).toEqual(['SELECT']);
      expect(
        await page
          .getByTestId('page-size')
          .locator('option')
          .evaluateAll((options) => options.map((option) => (option as HTMLOptionElement).value)),
      ).toEqual(['10', '25', '50', '100', 'all']);
      await expect(page.getByTestId('header')).toHaveCount(7);
      await expect(page.getByTestId('sort-button')).toHaveCount(7);
      await expect(page.getByTestId('filter-button')).toHaveCount(7);
      await expect(rows(page).first().getByTestId('cell')).toHaveCount(7);
      await expect(rows(page).first().getByTestId('cell').nth(1)).toHaveAttribute('data-field', 'customer');

      // Paging.
      await page.getByTestId('page-next').click();
      await expect(info).toHaveText('26–50 of 10,000');
      await page.getByTestId('page-previous').click();
      await expect(info).toHaveText('1–25 of 10,000');
      await page.getByTestId('page-last').click();
      await expect(info).toHaveText('9,976–10,000 of 10,000');
      await page.getByTestId('page-first').click();
      await expect(info).toHaveText('1–25 of 10,000');
      await page.getByTestId('page-size').selectOption('10');
      await expect(rows(page)).toHaveCount(10);
      await page.getByTestId('page-size').selectOption('all');
      await expect(info).toHaveText('1–10,000 of 10,000');
      await page.getByTestId('page-size').selectOption('25');

      // Three clicks: ascending, descending and the original order. Shift adds a column.
      const country = header(page, 'country');
      await country.getByTestId('sort-button').click();
      await expect(country).toHaveAttribute('aria-sort', 'ascending');
      await header(page, 'total')
        .getByTestId('sort-button')
        .click({ modifiers: ['Shift'] });
      await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'ascending');
      await expect(country).toHaveAttribute('aria-sort', 'ascending');
      // Without Shift the column sorts alone, one step on.
      await country.getByTestId('sort-button').click();
      await expect(country).toHaveAttribute('aria-sort', 'descending');
      await expect(header(page, 'total')).not.toHaveAttribute('aria-sort');
      await country.getByTestId('sort-button').click();
      await expect(country).not.toHaveAttribute('aria-sort');
      await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-00001');

      // Search reads the nested rows.
      await page.getByTestId('search').fill('SHP-00002-1');
      await expect(info).toHaveText('1–1 of 1');
      await expect(rows(page)).toHaveAttribute('data-row-id', 'ORD-00002');
      await expect(rows(page, 1)).toHaveCount(0);
      await page.getByTestId('search').fill('');
      await expect(info).toHaveText('1–25 of 10,000');

      // The filters.
      await expect(page.getByTestId('filter-panel')).toHaveCount(0);
      await header(page, 'customer').getByTestId('filter-button').click();
      await expect(page.getByTestId('filter-panel')).toBeVisible();
      expect(await tags(page, 'filter-text')).toEqual(['INPUT']);
      await page.getByTestId('filter-text').fill('berg');
      await expect(info).not.toHaveText('1–25 of 10,000');
      await page.keyboard.press('Escape');
      await expect(page.getByTestId('filter-panel')).toHaveCount(0);
      await header(page, 'status').getByTestId('filter-button').click();
      expect(await tags(page, 'filter-option')).toEqual(['INPUT', 'INPUT', 'INPUT', 'INPUT', 'INPUT']);
      await expect(page.getByTestId('filter-option').first()).toHaveAttribute('data-value', 'New');
      await page.keyboard.press('Escape');
      for (const field of ['ordered', 'total']) {
        await header(page, field).getByTestId('filter-button').click();
        expect(await tags(page, 'filter-from')).toEqual(['INPUT']);
        expect(await tags(page, 'filter-to')).toEqual(['INPUT']);
        await page.keyboard.press('Escape');
      }
      await page.getByTestId('search').fill('no such thing');
      await expect(page.getByTestId('table-empty')).toBeVisible();
      await expect(info).toHaveText('0–0 of 0');
      await page.getByTestId('filter-clear').click();
      await expect(page.getByTestId('table-empty')).toHaveCount(0);
      await expect(page.getByTestId('search')).toHaveValue('');
      await expect(info).toHaveText('1–25 of 10,000');
      await expect(page.getByTestId('table-loading')).toHaveCount(0);
      await expect(page.getByTestId('table-error')).toHaveCount(0);

      // Two levels of nested tables, sorted like the main table.
      // The first order has nothing below it, so nothing to open.
      await expect(rows(page).first().getByTestId('open-button')).toHaveCount(0);
      await page.locator('[data-row-id="ORD-00002"] [data-testid="open-button"]').click();
      await expect(rows(page, 1).first()).toHaveAttribute('data-row-id', 'SHP-00002-1');
      await header(page, 'weight', 1).getByTestId('sort-button').click();
      await expect(header(page, 'weight', 1)).toHaveAttribute('aria-sort', 'ascending');
      const shipment = page.locator('[data-testid="row"][data-row-id="SHP-00002-1"]');
      await shipment.getByTestId('open-button').click();
      await expect(rows(page, 2).first()).toHaveAttribute('data-row-id', /^ITM-00002-1-/);
      await expect(header(page, 'price', 2)).toBeVisible();

      expect(
        await page.evaluate(() => [localStorage.length, sessionStorage.length, document.cookie]),
      ).toEqual([0, 0, '']);
      expect(new URL(page.url()).search).toBe(`?source=${source}`);
    });
  }
}
