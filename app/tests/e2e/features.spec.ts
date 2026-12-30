import { expect, test } from '@playwright/test';
import { orders } from '../../data/generate.mjs';
import { column, DEMOS, header, open, openFilter, row, rowIds, rows, SOURCES, total, watchErrors } from './helpers';

const all = orders() as { id: string; customer: string; country: string; status: string; ordered: string; total: number; shipments: unknown[] }[];
const firstIds = (list: { id: string }[], count = 25) => list.slice(0, count).map(order => order.id);

for (const demo of DEMOS) {
  for (const source of SOURCES) {
    test.describe(`${demo}, rows in the ${source}`, () => {
      test.beforeEach(async ({ page }) => open(page, demo, source));

      test('starts with the orders as they are in the file', async ({ page }) => {
        await expect(page.getByTestId('page-info')).toHaveText('1–25 of 10,000');
        await total(page, 10000);
        expect(await rowIds(page)).toEqual(firstIds(all));
        await expect(page.getByTestId('page-size')).toHaveValue('25');
        await expect(row(page, 'ORD-00007').locator('[data-field=customer]')).toHaveText('Fish <b>&</b> Chips');
        await expect(row(page, 'ORD-00002').locator('[data-field=total]')).toHaveText('24,894.50');
        await expect(row(page, 'ORD-00002').locator('[data-field=ordered]')).toHaveText('8 Jun 2026');
        await expect(row(page, 'ORD-00002').locator('[data-field=delivered]')).toHaveText('–');
      });

      test('sorts ascending, descending and back', async ({ page }) => {
        const heading = header(page, 'total');
        const button = heading.getByTestId('sort-button');
        const by = (sign: number) => firstIds([...all].sort((a, b) => (a.total - b.total) * sign));
        await button.click();
        await expect(heading).toHaveAttribute('aria-sort', 'ascending');
        await expect.poll(() => rowIds(page)).toEqual(by(1));
        await button.click();
        await expect(heading).toHaveAttribute('aria-sort', 'descending');
        await expect.poll(() => rowIds(page)).toEqual(by(-1));
        await button.click();
        await expect(heading).not.toHaveAttribute('aria-sort', /./);
        await expect.poll(() => rowIds(page)).toEqual(firstIds(all));
      });

      test('combines search and filters, lists them and removes them', async ({ page }) => {
        await page.getByTestId('search').fill('BERG');
        await openFilter(page, 'status');
        await page.locator('[data-testid=filter-option][data-value=Shipped]').click();
        await page.locator('[data-testid=filter-option][data-value=Delivered]').click();
        await page.keyboard.press('Escape');
        await expect(page.getByTestId('filter-panel')).toHaveCount(0);
        await openFilter(page, 'total');
        await page.getByTestId('filter-from').fill('5000');
        await page.getByTestId('filter-to').fill('20000');
        await page.keyboard.press('Escape');
        await total(page, 246); // the number in reference/table.png
        await expect(page.locator('.chip span')).toHaveText(['Status: Shipped, Delivered', 'Total: 5,000.00 – 20,000.00']);
        await page.getByRole('button', { name: /^Remove filter Total/ }).click();
        await expect(page.locator('.chip')).toHaveCount(1);
        await page.getByTestId('filter-clear').click();
        await total(page, 10000);
        await expect(page.getByTestId('search')).toHaveValue('');
        await expect(page.getByTestId('filter-clear')).toBeHidden();
      });

      test('filters text and dates, both ends included', async ({ page }) => {
        await openFilter(page, 'country');
        await page.getByTestId('filter-text').fill('nor');
        await total(page, all.filter(order => order.country === 'Norway').length);
        await openFilter(page, 'ordered');
        await page.getByTestId('filter-from').fill('2026-03-01');
        await page.getByTestId('filter-to').fill('2026-03-01');
        await total(page, all.filter(order => order.country === 'Norway' && order.ordered === '2026-03-01').length);
        await expect(page.locator('.chip span')).toHaveText(['Country: “nor”', 'Ordered: 1 Mar 2026 – 1 Mar 2026']);
      });

      test('pages, and goes to the first page after a change', async ({ page }) => {
        const info = page.getByTestId('page-info');
        await expect(page.getByTestId('page-first')).toBeDisabled();
        await page.getByTestId('page-next').click();
        await expect(info).toHaveText('26–50 of 10,000');
        await page.getByTestId('page-last').click();
        await expect(info).toHaveText('9,976–10,000 of 10,000');
        await expect(page.getByTestId('page-next')).toBeDisabled();
        await page.getByTestId('page-previous').click();
        await expect(info).toHaveText('9,951–9,975 of 10,000');
        await header(page, 'customer').getByTestId('sort-button').click();
        await expect(info).toHaveText('1–25 of 10,000');
        await page.getByTestId('page-next').click();
        await page.getByTestId('page-size').selectOption('100');
        await expect(info).toHaveText('1–100 of 10,000');
        await expect(rows(page)).toHaveCount(100);
        await page.getByTestId('page-next').click();
        await page.getByTestId('search').fill('berg');
        await expect(info).toContainText('1–100 of');
      });

      test('shows all rows on one page and renders only those near the view', async ({ page }) => {
        await page.getByTestId('page-size').selectOption('all');
        await expect(page.getByTestId('page-info')).toHaveText('1–10,000 of 10,000');
        // From a server the count is already known while the rows are on their way.
        await expect(page.getByTestId('table-loading')).toHaveCount(0);
        await expect(rows(page).first()).toBeVisible();
        expect(await rows(page).count()).toBeLessThan(100);
        const scrollTo = (fraction: number) =>
          page.locator('.scroller').evaluate((node, at) => (node.scrollTop = (node.scrollHeight - node.clientHeight) * at), fraction);
        await scrollTo(1);
        await expect(row(page, 'ORD-10000')).toBeInViewport();
        await scrollTo(0.5);
        await expect(row(page, 'ORD-05000')).toBeVisible();
        await scrollTo(0);
        await expect(row(page, 'ORD-00001')).toBeInViewport();
      });

      test('opens two levels of nested tables and sorts them', async ({ page }) => {
        await expect(row(page, 'ORD-00001').getByTestId('open-button')).toHaveCount(0);
        const button = row(page, 'ORD-00002').getByTestId('open-button');
        await button.click();
        await expect(button).toHaveAttribute('aria-expanded', 'true');
        await expect(rows(page, 1)).toHaveCount(3);
        await row(page, 'SHP-00002-1').getByTestId('open-button').click();
        await expect(rows(page, 2)).toHaveCount(2);
        await expect(page.locator('[data-testid=filter-button]')).toHaveCount(7);

        const weight = header(page, 'weight', 1);
        await weight.getByTestId('sort-button').click();
        await weight.getByTestId('sort-button').click();
        await expect(weight).toHaveAttribute('aria-sort', 'descending');
        expect(await column(page, 'weight', 1)).toEqual(['12.9', '12.0', '5.9']);
        await expect(rows(page, 2)).toHaveCount(2); // stays open
        await header(page, 'price', 2).getByTestId('sort-button').click();
        expect(await column(page, 'price', 2)).toEqual(['399.00', '899.00']);

        // Open rows stay open when the main table is sorted or paged.
        await header(page, 'id').getByTestId('sort-button').click();
        await expect(rows(page, 2)).toHaveCount(2);
        await button.click();
        await expect(rows(page, 1)).toHaveCount(0);
      });

      test('says when nothing is found', async ({ page }) => {
        await page.getByTestId('search').fill('xyz');
        await expect(page.getByTestId('table-empty')).toBeVisible();
        await expect(page.getByTestId('page-info')).toHaveText('0–0 of 0');
        await total(page, 0);
        await expect(page.getByTestId('page-next')).toBeDisabled();
        await page.getByTestId('search').fill('berg');
        await expect(page.getByTestId('table-empty')).toHaveCount(0);
      });
    });
  }

  test(`${demo} has no errors in the console`, async ({ page }) => {
    const errors = watchErrors(page);
    for (const source of SOURCES) {
      await open(page, demo, source);
      await page.getByTestId('search').pressSequentially('berg', { delay: 30 });
      await row(page, 'ORD-00020').getByTestId('open-button').click();
    }
    expect(errors).toEqual([]);
  });
}
