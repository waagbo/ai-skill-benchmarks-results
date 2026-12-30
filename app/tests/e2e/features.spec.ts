/** The features, in each demo with each data source. Both sources have to give the same rows. */
import { expect, test } from '@playwright/test';
import {
  demos, expectRows, expectTotal, filterButton, header, open, openButton, option, orders, row, rows,
  sortButton, sources,
} from './table.ts';

for (const demo of demos) {
  for (const source of sources) {
    test.describe(`${demo}, ${source}`, () => {
      test.beforeEach(({ page }) => open(page, demo, source));

      test('starts with the orders as they are in the file, 25 per page', async ({ page }) => {
        await expectRows(page, Array.from({ length: 25 }, (_, i) => `ORD-${String(i + 1).padStart(5, '0')}`));
        await expectTotal(page, 10000);
        await expect(page.getByTestId('page-info')).toHaveText('1–25 of 10,000');
        await expect(page.getByTestId('page-size')).toHaveValue('25');
        await expect(page.getByTestId('page-size').locator('option')).toHaveCount(5);
        await expect(row(page, 'ORD-00005').getByTestId('cell')).toHaveText([
          'ORD-00005', 'Åsgård Bikes', 'Iceland', 'Delivered', '9 May 2026', '28 May 2026', '23,056.50',
        ]);
        await expect(row(page, 'ORD-00007').locator('[data-field="customer"]')).toHaveText('Fish <b>&</b> Chips');
        await expect(row(page, 'ORD-00001').locator('[data-field="delivered"]')).toHaveText('–');
      });

      // The rows and the numbers of `reference/table.png`.
      test('gives the rows of the reference image', async ({ page }) => {
        await page.getByTestId('search').fill('berg');
        await filterButton(page, 'status').click();
        await option(page, 'Shipped').click();
        await option(page, 'Delivered').click();
        await page.keyboard.press('Escape');
        await filterButton(page, 'total').click();
        await page.getByTestId('filter-from').fill('5000');
        await page.getByTestId('filter-to').fill('20000');
        await page.keyboard.press('Escape');
        await sortButton(page, 'total').click();
        await sortButton(page, 'total').click();

        await expectTotal(page, 246);
        await expect(page.getByTestId('page-info')).toHaveText('1–25 of 246');
        await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'descending');
        await expect(page.locator('.chip span')).toHaveText([
          'Status: Shipped, Delivered', 'Total: 5,000.00 – 20,000.00',
        ]);
        await expect.poll(async () =>
          (await rows(page).evaluateAll((all) => all.map((one) => one.getAttribute('data-row-id')))).slice(0, 13),
        ).toEqual(orders(6499, 6340, 1086, 749, 324, 9175, 8370, 6210, 6996, 7018, 1032, 3871, 3209));
      });

      test('sorts ascending, then descending, then back to the original order', async ({ page }) => {
        const total = row(page, 'ORD-00001').locator('[data-field="total"]');
        const firstId = () => rows(page).first().getAttribute('data-row-id');

        await header(page, 'customer').click();
        await expect(header(page, 'customer')).toHaveAttribute('aria-sort', 'ascending');
        // Å sorts with A, after "Aalto".
        await expect(rows(page).first().locator('[data-field="customer"]')).toHaveText('Aalto Bikes');
        const ascending = await firstId();

        await sortButton(page, 'customer').click();
        await expect(header(page, 'customer')).toHaveAttribute('aria-sort', 'descending');
        await expect(rows(page).first().locator('[data-field="customer"]')).toHaveText('Zielinski Toys');
        expect(await firstId()).not.toBe(ascending);

        await sortButton(page, 'customer').click();
        await expect(header(page, 'customer')).not.toHaveAttribute('aria-sort');
        await expect(total).toHaveText('5,888.00');
        await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-00001');
      });

      test('puts rows without a date last in both directions', async ({ page }) => {
        const delivered = rows(page).first().locator('[data-field="delivered"]');
        await sortButton(page, 'delivered').click();
        await expect(delivered).toHaveText('6 Jan 2026');
        await sortButton(page, 'delivered').click();
        await expect(delivered).toHaveText('27 Dec 2026');
        await page.getByTestId('page-last').click();
        await expect(rows(page).last().locator('[data-field="delivered"]')).toHaveText('–');
      });

      test('sorts a status in the order of its choices', async ({ page }) => {
        const status = rows(page).first().locator('[data-field="status"]');
        await sortButton(page, 'status').click();
        await expect(status).toHaveText('New');
        await sortButton(page, 'status').click();
        await expect(status).toHaveText('Returned');
      });

      test('searches all text columns and ignores case', async ({ page }) => {
        await page.getByTestId('search').fill('NORWAY');
        await expect(rows(page).first().locator('[data-field="country"]')).toHaveText('Norway');
        const total = await page.getByTestId('page-info').getAttribute('data-total');
        await page.getByTestId('search').fill('norway');
        await expectTotal(page, Number(total));
        await page.getByTestId('search').fill('ord-00042');
        await expectRows(page, orders(42));
        // Status is not a text column.
        await page.getByTestId('search').fill('returned');
        await expect(page.getByTestId('table-empty')).toBeVisible();
        await expect(page.getByTestId('page-info')).toHaveText('0–0 of 0');
        await expect(rows(page)).toHaveCount(0);
        await page.getByTestId('filter-clear').click();
        await expectTotal(page, 10000);
        await expect(page.getByTestId('search')).toHaveValue('');
        await expect(page.getByTestId('table-empty')).toHaveCount(0);
      });

      test('filters by text, choices and ranges, and shows each as an active filter', async ({ page }) => {
        await filterButton(page, 'customer').click();
        await expect(page.getByTestId('filter-panel')).toBeVisible();
        await page.getByTestId('filter-text').fill('SCHÄFER TOYS');
        await expect(rows(page).first().locator('[data-field="customer"]')).toHaveText('Schäfer Toys');
        await page.keyboard.press('Escape');
        await expect(page.getByTestId('filter-panel')).toHaveCount(0);
        await expect(filterButton(page, 'customer')).toBeFocused();

        // Both ends of a range belong to it.
        await filterButton(page, 'ordered').click();
        await page.getByTestId('filter-from').fill('2026-03-04');
        await page.getByTestId('filter-to').fill('2026-03-04');
        await expect(rows(page).first().locator('[data-field="ordered"]')).toHaveText('4 Mar 2026');
        await expect(row(page, 'ORD-00004')).toBeVisible();
        await expect(page.locator('.chip span')).toHaveText([
          'Customer: “SCHÄFER TOYS”', 'Ordered: 4 Mar 2026 – 4 Mar 2026',
        ]);

        await filterButton(page, 'status').click();
        await expect(page.getByTestId('filter-option')).toHaveCount(5);
        await option(page, 'New').click();
        await expect(page.getByTestId('table-empty')).toBeVisible();
        await option(page, 'Shipped').click();
        await expect(row(page, 'ORD-00004')).toBeVisible();

        await page.getByRole('button', { name: 'Remove the filter of Status' }).click();
        await page.getByRole('button', { name: 'Remove the filter of Ordered' }).click();
        await page.getByRole('button', { name: 'Remove the filter of Customer' }).click();
        await expectTotal(page, 10000);
        await expect(page.getByTestId('filter-clear')).toBeHidden();
      });

      test('pages, and goes back to the first page after a change', async ({ page }) => {
        const info = page.getByTestId('page-info');
        await expect(page.getByTestId('page-first')).toBeDisabled();
        await expect(page.getByTestId('page-previous')).toBeDisabled();
        await page.getByTestId('page-next').click();
        await expect(info).toHaveText('26–50 of 10,000');
        await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-00026');
        await page.getByTestId('page-last').click();
        await expect(info).toHaveText('9,976–10,000 of 10,000');
        await expect(page.getByTestId('page-next')).toBeDisabled();
        await page.getByTestId('page-previous').click();
        await expect(info).toHaveText('9,951–9,975 of 10,000');

        await sortButton(page, 'id').click();
        await expect(info).toHaveText('1–25 of 10,000');
        await page.getByTestId('page-next').click();
        await page.getByTestId('page-size').selectOption('10');
        await expect(info).toHaveText('1–10 of 10,000');
        await expect(rows(page)).toHaveCount(10);
        await page.getByTestId('page-next').click();
        await page.getByTestId('search').fill('a');
        await expect(info).toContainText('1–10 of');
        await page.getByTestId('page-first').isDisabled();
        await page.getByTestId('page-size').selectOption('100');
        await expect(rows(page)).toHaveCount(100);
      });

      test('opens two levels of nested tables, and sorts them', async ({ page }) => {
        await expect(openButton(page, 'ORD-00001')).toHaveCount(0);
        await openButton(page, 'ORD-00002').click();
        await expect(openButton(page, 'ORD-00002')).toHaveAttribute('aria-expanded', 'true');
        await expectRows(page, ['SHP-00002-1', 'SHP-00002-2', 'SHP-00002-3'], 1);
        await openButton(page, 'SHP-00002-1').click();
        await expectRows(page, ['ITM-00002-1-1', 'ITM-00002-1-2'], 2);
        await expect(row(page, 'ITM-00002-1-1').getByTestId('cell')).toHaveText([
          'ITM-00002-1-1', 'Board game', '8', '399.00',
        ]);
        await expect(row(page, 'SHP-00002-1').locator('[data-field="weight"]')).toHaveText('5.9');
        // Nested tables have no filters.
        await expect(header(page, 'carrier', 1).getByTestId('filter-button')).toHaveCount(0);

        await sortButton(page, 'weight', 1).click();
        await sortButton(page, 'weight', 1).click();
        await expect(header(page, 'weight', 1)).toHaveAttribute('aria-sort', 'descending');
        await expectRows(page, ['SHP-00002-3', 'SHP-00002-2', 'SHP-00002-1'], 1);
        await expectRows(page, ['ITM-00002-1-1', 'ITM-00002-1-2'], 2);
        await sortButton(page, 'product', 2).click();
        await expectRows(page, ['ITM-00002-1-2', 'ITM-00002-1-1'], 2);
        // Sorting a nested table leaves the main table alone.
        await expect(page.getByTestId('page-info')).toHaveText('1–25 of 10,000');

        await openButton(page, 'ORD-00002').click();
        await expect(rows(page, 1)).toHaveCount(0);
        await expect(rows(page, 2)).toHaveCount(0);
      });
    });
  }
}
