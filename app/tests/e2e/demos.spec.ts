// What the three demos have to do, with the rows in the browser and on the server.
import { expect, test } from '@playwright/test';
import {
  column, DEMOS, expectTotal, filterButton, header, open, option, row, rowIds, rows, sortButton, SOURCES,
} from './helpers.ts';

for (const demo of DEMOS) {
  for (const source of SOURCES) {
    test.describe(`${demo}, rows in the ${source}`, () => {
      let problems: string[] = [];
      test.beforeEach(async ({ page }) => {
        problems = await open(page, demo, source);
      });
      test.afterEach(() => {
        expect(problems).toEqual([]);
      });

      test('starts with the orders as they are in the file', async ({ page }) => {
        await expectTotal(page, 10000, '1–25 of 10,000');
        expect(await rowIds(page)).toEqual(Array.from({ length: 25 }, (_, i) => `ORD-${String(i + 1).padStart(5, '0')}`));
        await expect(row(page, 'ORD-00001').getByTestId('cell')).toHaveText(
          ['ORD-00001', 'Berg Books', 'Poland', 'Packed', '18 Jul 2026', '–', '5,888.00'],
        );
        await expect(row(page, 'ORD-00007').locator('[data-field=customer]')).toHaveText('Fish <b>&</b> Chips');
        await expect(page.locator('b')).toHaveCount(0);
        await expect(page.getByTestId('filter-clear')).toBeHidden();
        await expect(page.getByTestId('filter-panel')).toHaveCount(0);
        for (const state of ['table-loading', 'table-empty', 'table-error']) await expect(page.getByTestId(state)).toHaveCount(0);
      });

      test('searches, filters and sorts together, as in the reference', async ({ page }) => {
        await page.getByTestId('search').fill('berg');
        await filterButton(page, 'status').click();
        await option(page, 'Delivered').click();
        await option(page, 'Shipped').click();
        await page.keyboard.press('Escape');
        await expect(page.getByTestId('filter-panel')).toHaveCount(0);
        await filterButton(page, 'total').click();
        await page.getByTestId('filter-from').fill('5000');
        await page.getByTestId('filter-to').fill('20000');
        await page.keyboard.press('Escape');
        await sortButton(page, 'total').click();
        await sortButton(page, 'total').click();

        await expectTotal(page, 246, '1–25 of 246');
        await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'descending');
        await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-06499');
        expect((await rowIds(page)).slice(0, 5)).toEqual(['ORD-06499', 'ORD-06340', 'ORD-01086', 'ORD-00749', 'ORD-00324']);
        await expect(page.getByRole('button', { name: /^Remove filter/ })).toHaveText(
          ['Status: Shipped, Delivered', 'Total: 5,000.00 – 20,000.00'],
        );

        await page.getByRole('button', { name: 'Remove filter Total: 5,000.00 – 20,000.00' }).click();
        await expect(page.getByRole('button', { name: /^Remove filter/ })).toHaveCount(1);
        await page.getByTestId('filter-clear').click();
        await expectTotal(page, 10000);
        await expect(page.getByTestId('search')).toHaveValue('');
        await expect(page.getByTestId('filter-clear')).toBeHidden();
        // Clearing leaves the sort order.
        await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'descending');
      });

      test('filters text and dates, with both ends in the range', async ({ page }) => {
        await filterButton(page, 'customer').click();
        await page.getByTestId('filter-text').fill('ÅSGÅRD');
        await expect.poll(async () => (await column(page, 'customer')).every((name) => name.startsWith('Åsgård'))).toBe(true);
        await page.keyboard.press('Escape');
        await page.getByTestId('filter-clear').click();
        await filterButton(page, 'ordered').click();
        await page.getByTestId('filter-from').fill('2026-03-01');
        await page.getByTestId('filter-to').fill('2026-03-01');
        const orders = (await (await page.request.get('/data/orders.json')).json()) as { ordered: string }[];
        const onThatDay = orders.filter((order) => order.ordered === '2026-03-01').length;
        expect(onThatDay).toBeGreaterThan(0);
        await expectTotal(page, onThatDay);
        await expect(rows(page)).toHaveCount(Math.min(25, onThatDay));
        expect(new Set(await column(page, 'ordered'))).toEqual(new Set(['1 Mar 2026']));
        await expect(page.getByRole('button', { name: /^Remove filter/ })).toHaveText(['Ordered: 1 Mar 2026 – 1 Mar 2026']);
        // The fields show the filter when it is opened again.
        await page.keyboard.press('Escape');
        await filterButton(page, 'ordered').click();
        await expect(page.getByTestId('filter-from')).toHaveValue('2026-03-01');
      });

      test('sorts ascending, descending and back to the original order', async ({ page }) => {
        const original = await rowIds(page);
        await header(page, 'customer').click({ position: { x: 4, y: 4 } });
        await expect(header(page, 'customer')).toHaveAttribute('aria-sort', 'ascending');
        await expect(rows(page).first().locator('[data-field=customer]')).toHaveText('Aalto Bikes');
        const ascending = await rowIds(page);
        // Equal customers keep the order of the file, in both directions.
        expect(ascending).toEqual([...ascending].sort());
        await sortButton(page, 'customer').click();
        await expect(header(page, 'customer')).toHaveAttribute('aria-sort', 'descending');
        await expect(rows(page).first().locator('[data-field=customer]')).toHaveText('Zielinski Toys');
        const descending = await rowIds(page);
        expect(descending).toEqual([...descending].sort());
        await sortButton(page, 'customer').click();
        await expect(page.locator('[data-testid=header][aria-sort]')).toHaveCount(0);
        await expect.poll(() => rowIds(page)).toEqual(original);
      });

      test('pages, and returns to the first page after a change', async ({ page }) => {
        const first = page.getByTestId('page-first');
        const previous = page.getByTestId('page-previous');
        const next = page.getByTestId('page-next');
        const last = page.getByTestId('page-last');
        await expect(first).toBeDisabled();
        await expect(previous).toBeDisabled();
        await next.click();
        await expectTotal(page, 10000, '26–50 of 10,000');
        await last.click();
        await expectTotal(page, 10000, '9,976–10,000 of 10,000');
        await expect(next).toBeDisabled();
        await expect(last).toBeDisabled();
        await previous.click();
        await expectTotal(page, 10000, '9,951–9,975 of 10,000');
        await first.click();
        await expectTotal(page, 10000, '1–25 of 10,000');

        for (const change of [
          () => sortButton(page, 'total').click(),
          () => page.getByTestId('page-size').selectOption('10'),
          () => page.getByTestId('search').fill('a'),
          async () => {
            await filterButton(page, 'status').click();
            await option(page, 'New').click();
            await page.keyboard.press('Escape');
          },
        ]) {
          await next.click();
          await expect(page.getByTestId('page-info')).toHaveText(/^(11|26)–/);
          await change();
          await expect(page.getByTestId('page-info')).toHaveText(/^1–(10|25) of/);
        }
        await expect(rows(page)).toHaveCount(10);
        await page.getByTestId('page-size').selectOption('100');
        await expect(rows(page)).toHaveCount(100);
      });

      test('opens two levels of nested tables, which can be sorted', async ({ page }) => {
        await expect(row(page, 'ORD-00001').getByTestId('open-button')).toHaveCount(0);
        const order = row(page, 'ORD-00002').getByTestId('open-button');
        await order.click();
        await expect(order).toHaveAttribute('aria-expanded', 'true');
        await expect(rows(page, 1)).toHaveCount(3);
        const shipment = row(page, 'SHP-00002-1').getByTestId('open-button');
        await shipment.click();
        await expect(rows(page, 2)).toHaveCount(2);
        await expect(row(page, 'ITM-00002-1-1').getByTestId('cell')).toHaveText(['ITM-00002-1-1', 'Board game', '8', '399.00']);
        await expect(row(page, 'SHP-00002-2').getByTestId('cell')).toHaveText(['SHP-00002-2', 'PostNord', '10 Jun 2026', '12.0']);
        await expect(page.locator('[data-testid=row][data-level="2"] [data-testid=open-button]')).toHaveCount(0);

        await sortButton(page, 'weight', 1).click();
        await sortButton(page, 'weight', 1).click();
        await expect(header(page, 'weight', 1)).toHaveAttribute('aria-sort', 'descending');
        expect(await column(page, 'weight', 1)).toEqual(['12.9', '12.0', '5.9']);
        // The open shipment stays open, and keeps its place below its row.
        await expect(rows(page, 2)).toHaveCount(2);
        await sortButton(page, 'price', 2).click();
        expect(await column(page, 'price', 2)).toEqual(['399.00', '899.00']);
        await sortButton(page, 'weight', 1).click();
        await expect.poll(() => rowIds(page, 1)).toEqual(['SHP-00002-1', 'SHP-00002-2', 'SHP-00002-3']);
        // Sorting a nested table does not touch the main table.
        await expectTotal(page, 10000);

        // The row stays open when the main table is sorted.
        await sortButton(page, 'id').click();
        await expect(rows(page, 1)).toHaveCount(3);
        await order.click();
        await expect(rows(page, 1)).toHaveCount(0);
        await expect(rows(page, 2)).toHaveCount(0);
      });

      test('shows all rows, rendering only those in view', async ({ page }) => {
        await page.getByTestId('page-size').selectOption('all');
        await expectTotal(page, 10000, '1–10,000 of 10,000');
        // With a server, the total is known before the rows are there.
        await expect(rows(page).first()).toBeVisible();
        for (const id of ['page-first', 'page-previous', 'page-next', 'page-last']) await expect(page.getByTestId(id)).toBeDisabled();
        expect(await rows(page).count()).toBeLessThan(60);
        const viewport = page.locator('data-table .viewport');
        for (const [fraction, id] of [[0.5, 'ORD-05001'], [1, 'ORD-10000'], [0, 'ORD-00001']] as const) {
          await viewport.evaluate((element, f) => (element.scrollTop = f * element.scrollHeight - (f === 0.5 ? 20 : 0)), fraction);
          await expect(row(page, id)).toBeInViewport();
        }
        // The headings stay while scrolling.
        await viewport.evaluate((element) => (element.scrollTop = 100_000));
        await expect(header(page, 'id')).toBeInViewport();
        const top = await header(page, 'id').boundingBox();
        const box = await viewport.boundingBox();
        expect(Math.abs(top!.y - box!.y)).toBeLessThan(2);
      });

      test('says when nothing is found', async ({ page }) => {
        await page.getByTestId('search').fill('xyz');
        await expect(page.getByTestId('table-empty')).toContainText('Nothing found');
        await expectTotal(page, 0, '0–0 of 0');
        await expect(rows(page)).toHaveCount(0);
        await page.getByTestId('search').fill('');
        await expect(rows(page)).toHaveCount(25);
        await expect(page.getByTestId('table-empty')).toHaveCount(0);
      });
    });
  }
}
