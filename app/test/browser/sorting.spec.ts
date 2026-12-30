// Sorting by the headings. The expected rows were worked out from data/orders.json apart from the table.
import { expect, test, type Page } from '@playwright/test';

const heading = (page: Page, field: string) => page.locator(`[data-testid=header][data-field=${field}]`);
const button = (page: Page, field: string) => heading(page, field).getByTestId('sort-button');
const firstRow = (page: Page) => page.getByTestId('row').first();

test('a click sorts by one column: ascending, descending, then the original order', async ({ page }) => {
  await page.goto('/demo/html');
  const info = page.getByTestId('page-info');
  const total = heading(page, 'total');
  await page.getByTestId('page-next').click();
  await expect(info).toHaveText('26–50 of 10,000');

  await button(page, 'total').click();
  await expect(info).toHaveText('1–25 of 10,000');
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-01525');
  await expect(total).toHaveAttribute('aria-sort', 'ascending');
  await expect(button(page, 'total')).toHaveAccessibleName('Total, sorted ascending');
  await expect(button(page, 'total')).toBeFocused();
  await expect(page.getByText('Sorted by Total ascending')).toBeAttached();

  await button(page, 'total').click();
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-01155');
  await expect(total).toHaveAttribute('aria-sort', 'descending');

  await button(page, 'total').click();
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-00001');
  await expect(total).not.toHaveAttribute('aria-sort');
  await expect(button(page, 'total')).toHaveAccessibleName('Total');
  await expect(page.getByText('Rows in original order')).toBeAttached();

  // A click on another column sorts by that column alone.
  await button(page, 'total').click();
  await button(page, 'status').click();
  await expect(heading(page, 'status')).toHaveAttribute('aria-sort', 'ascending');
  await expect(total).not.toHaveAttribute('aria-sort');
});

test('Shift-click adds a column, turns it and takes it out, selecting no text', async ({ page }) => {
  await page.goto('/demo/html');
  const status = button(page, 'status');
  const total = button(page, 'total');
  await status.click();
  // Somewhere for a selection to start from.
  await page.getByTestId('cell').first().click();

  await total.click({ modifiers: ['Shift'] });
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-06440');
  await expect(status).toHaveAccessibleName('Status, sorted ascending, 1 of 2 in the sort order');
  await expect(total).toHaveAccessibleName('Total, sorted ascending, 2 of 2 in the sort order');
  await expect(status).toHaveText('Status1');
  await expect(total).toHaveText('Total2');
  await expect(total).toBeFocused();
  expect(await page.evaluate(() => String(getSelection()))).toBe('');

  await total.click({ modifiers: ['Shift'] });
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-03073');
  await expect(heading(page, 'total')).toHaveAttribute('aria-sort', 'descending');
  await expect(page.getByText('Sorted by Status ascending, then Total descending')).toBeAttached();

  // Turned where it is: still first.
  await status.click({ modifiers: ['Shift'] });
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-00179');
  await expect(status).toHaveText('Status1');

  // Taken out, and the one after it moves up. Alone, it has no place to show.
  await status.click({ modifiers: ['Shift'] });
  await expect(heading(page, 'status')).not.toHaveAttribute('aria-sort');
  await expect(total).toHaveAccessibleName('Total, sorted descending');
  await expect(total).toHaveText('Total');
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-01155');

  // Without Shift, one of several columns starts over, alone and ascending.
  await status.click({ modifiers: ['Shift'] });
  await total.click();
  await expect(heading(page, 'total')).toHaveAttribute('aria-sort', 'ascending');
  await expect(heading(page, 'status')).not.toHaveAttribute('aria-sort');
});

test('the keyboard sorts, with Shift for several columns, and focus stays on the button', async ({ page }) => {
  await page.goto('/demo/html');
  const status = button(page, 'status');
  const total = button(page, 'total');

  await status.focus();
  await page.keyboard.press('Enter');
  await expect(heading(page, 'status')).toHaveAttribute('aria-sort', 'ascending');
  await expect(status).toBeFocused();

  await total.focus();
  await page.keyboard.press('Shift+Enter');
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-06440');
  await page.keyboard.press('Shift+Space');
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-03073');
  await expect(total).toBeFocused();
  await page.keyboard.press('Space');
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-01525');
  await expect(heading(page, 'status')).not.toHaveAttribute('aria-sort');

  // Columns written anew keep the Sort order and the focus. A column that goes is no longer sorted by.
  const rewrite = (without: string) =>
    page.evaluate((without) => {
      const table = document.querySelector('data-table')!;
      table.columns = table.columns.filter((column) => column.field !== without).map((column) => ({ ...column }));
    }, without);
  await rewrite('');
  await expect(total).toBeFocused();
  await expect(heading(page, 'total')).toHaveAttribute('aria-sort', 'ascending');
  await rewrite('total');
  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-00001');
});

test('headings keep their widths as the Sort order appears in them', async ({ page }) => {
  await page.goto('/demo/html');
  await expect(firstRow(page)).toBeVisible();
  const widths = () => page.getByTestId('header').evaluateAll((all) => all.map((th) => th.getBoundingClientRect().width));
  const asLoaded = await widths();
  await button(page, 'customer').click();
  await button(page, 'total').click({ modifiers: ['Shift'] });
  expect(await widths()).toEqual(asLoaded);

  // Few rows, all shown in any order, so that only the headings could change a width.
  await page.evaluate(() => {
    const table = document.querySelector('data-table')!;
    table.columns = [
      { field: 'a', header: 'First' },
      { field: 'b', header: 'Second', type: 'number' },
    ];
    table.rows = [
      { a: 'x', b: 2 },
      { a: 'y', b: 1 },
    ];
  });
  const before = await widths();

  await button(page, 'b').click();
  expect(await widths()).toEqual(before);
  await button(page, 'a').click({ modifiers: ['Shift'] });
  await expect(button(page, 'a')).toHaveText('First2');
  expect(await widths()).toEqual(before);
});

test('all rows on one page sort too, and show the top of the new order', async ({ page }) => {
  await page.goto('/demo/html');
  await page.getByTestId('page-size').selectOption('all');
  await page.getByRole('region', { name: 'Rows' }).evaluate((area) => (area.scrollTop = 5000));

  await button(page, 'total').click();

  await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-01525');
  await expect(firstRow(page)).toBeInViewport();
  await expect(page.getByTestId('page-info')).toHaveText('1–10,000 of 10,000');
  await expect(button(page, 'total')).toBeFocused();
});

for (const demo of ['html', 'react', 'blazor']) {
  for (const source of ['browser', 'server']) {
    test(`the ${demo} demo sorts by several columns with the ${source} source`, async ({ page }) => {
      let asked: unknown;
      page.on('request', (request) => {
        if (request.url().endsWith('/api/orders/query')) asked = request.postDataJSON().sort;
      });
      await page.goto(`/demo/${demo}?source=${source}`);
      await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-00001');

      await button(page, 'status').click();
      await button(page, 'total').click({ modifiers: ['Shift'] });
      await button(page, 'total').click({ modifiers: ['Shift'] });

      await expect(firstRow(page)).toHaveAttribute('data-row-id', 'ORD-03073');
      await expect(page.getByTestId('page-info')).toHaveText('1–25 of 10,000');
      await expect(button(page, 'total')).toBeFocused();
      // A Blazor application gets the fields as its columns name them.
      const [status, total] = demo === 'blazor' ? ['Status', 'Total'] : ['status', 'total'];
      const sort = [
        { field: status, direction: 'ascending' },
        { field: total, direction: 'descending' },
      ];
      expect(asked).toEqual(source === 'server' ? sort : undefined);
    });
  }
}

test('Shift held for a space typed in a filter does not make the next click add to the Sort order', async ({ page }) => {
  await page.goto('/demo/html');
  await button(page, 'total').click();

  await heading(page, 'customer').getByTestId('filter-button').click();
  await page.getByTestId('filter-text').press('Shift+Space');
  await page.keyboard.press('Escape');
  await button(page, 'country').click();

  await expect(heading(page, 'country')).toHaveAttribute('aria-sort', 'ascending');
  await expect(heading(page, 'total')).not.toHaveAttribute('aria-sort');
});
