import { expect, test, type Page } from '@playwright/test';
import { loadComponent, openBlankPage, openTable, setProperties } from './support/page.js';

const columns = [{ field: 'n', header: 'N', type: 'number' }];
const rows = Array.from({ length: 5000 }, (_, i) => ({ n: i + 1 }));
const viewport = (page: Page) => page.locator('.viewport');
const scrollTo = (page: Page, top: number) =>
  viewport(page).evaluate((element, y) => (element.scrollTop = y), top);

test.beforeEach(async ({ page }) => openTable(page, { columns, rows, query: { pageSize: 'all' } }));

test('draws only the rows in and near view', async ({ page }) => {
  await expect(page.getByTestId('cell').first()).toHaveText('1');
  expect(await page.getByTestId('row').count()).toBeLessThan(60);
  await expect(page.getByRole('table')).toHaveAttribute('aria-rowcount', '5001');
  await expect(page.getByTestId('row').first()).toHaveAttribute('aria-rowindex', '2');

  await scrollTo(page, 2500 * 40);
  await expect(page.getByRole('cell', { name: '2,501', exact: true })).toBeInViewport();
  await expect(page.locator('[data-testid="row"][aria-rowindex="2502"]')).toHaveText('2,501');

  await scrollTo(page, 1e9);
  await expect(page.getByRole('cell', { name: '5,000', exact: true })).toBeInViewport();
});

test('keeps the headings in view and the widths and position stable', async ({ page }) => {
  const header = page.getByTestId('header');
  const before = await header.boundingBox();

  await scrollTo(page, 100000);
  await expect(header).toBeInViewport();
  expect(await header.boundingBox()).toEqual(before);
  expect(await viewport(page).evaluate((element) => element.scrollTop)).toBe(100000);
});

test('draws the whole of a page of 100 rows', async ({ page }) => {
  await page.getByTestId('page-size').selectOption('100');

  await expect(page.getByTestId('row')).toHaveCount(100);
  await expect(page.getByRole('table')).not.toHaveAttribute('aria-rowcount');
});

test('goes back to the top for the rows of a new sort order', async ({ page }) => {
  await scrollTo(page, 100000);
  await page.getByTestId('sort-button').click();

  await expect.poll(() => viewport(page).evaluate((element) => element.scrollTop)).toBe(0);
});

// An application's styles can make rows differ in height.
for (const [what, css] of [
  ['the text of some rows wraps', 'data-table::part(cell) { white-space: normal }'],
  ['the rows are made lower than their buttons', 'data-table { --data-table-row-height: 20px }'],
] as const) {
  test(`keeps working when ${what}`, async ({ page }) => {
    const errors: string[] = [];
    page.on('pageerror', (error) => errors.push(error.message));
    await openBlankPage(page, `<style>${css}</style><data-table></data-table>`);
    await loadComponent(page);
    const text = [{ field: 'text', header: 'Text' }];
    await setProperties(page, {
      columns: text,
      nested: { field: 'parts', label: 'Parts', columns: text },
      query: { pageSize: 'all' },
      rows: Array.from({ length: 500 }, (_, i) => ({
        text: i % 3 ? `row ${i + 1}` : 'a long text '.repeat(40),
        parts: i % 2 ? [{ text: 'part' }] : [],
      })),
    });
    await expect(page.getByTestId('page-info')).toHaveText('1–500 of 500');

    // In the middle, rows fill the view: nothing of what stands in for the others shows.
    await scrollTo(page, 5000);
    await expect
      .poll(() =>
        viewport(page).evaluate((element) => {
          const view = element.getBoundingClientRect();
          return [...element.querySelectorAll('.spacer')].filter((spacer) => {
            const { top, bottom } = spacer.getBoundingClientRect();
            return bottom > view.top + 41 && top < view.bottom - 1;
          }).length;
        }),
      )
      .toBe(0);
    // The last row can be reached.
    await expect(async () => {
      await scrollTo(page, 1e9);
      await expect(page.getByRole('cell', { name: 'row 500', exact: true })).toBeInViewport({ timeout: 100 });
    }).toPass({ timeout: 5000 });
    expect(errors).toEqual([]);
  });
}
