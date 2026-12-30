// Everything without a mouse.
import { expect, test } from '@playwright/test';
import { expectTotal, filterButton, header, open, option, row, rows, sortButton } from './helpers.ts';

test.beforeEach(async ({ page }) => {
  await open(page, 'html', 'browser');
});

test('sorts from the headings', async ({ page }) => {
  await page.getByTestId('search').focus();
  await page.keyboard.press('Tab'); // the scrolling area
  await page.keyboard.press('Tab');
  await expect(sortButton(page, 'id')).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(header(page, 'id')).toHaveAttribute('aria-sort', 'ascending');
  await page.keyboard.press('Space');
  await expect(header(page, 'id')).toHaveAttribute('aria-sort', 'descending');
  await expect(sortButton(page, 'id')).toBeFocused();
});

test('filters, and Escape closes the filter', async ({ page }) => {
  await filterButton(page, 'customer').focus();
  await page.keyboard.press('Enter');
  await expect(page.getByTestId('filter-text')).toBeFocused();
  await page.keyboard.type('toys');
  await expect(page.getByTestId('page-info')).not.toHaveText(/10,000/);
  await page.keyboard.press('Escape');
  await expect(page.getByTestId('filter-panel')).toHaveCount(0);
  await expect(filterButton(page, 'customer')).toBeFocused();
  await expect(filterButton(page, 'customer')).toHaveAttribute('aria-expanded', 'false');

  await filterButton(page, 'status').focus();
  await page.keyboard.press('Enter');
  await expect(option(page, 'New')).toBeFocused();
  await page.keyboard.press('Space');
  await page.keyboard.press('Tab');
  await page.keyboard.press('Space');
  await expect(option(page, 'Packed')).toBeChecked();
  await expect(page.getByRole('button', { name: 'Remove filter Status: New, Packed' })).toBeVisible();
});

test('Tab past the last field closes the filter, in both directions', async ({ page }) => {
  for (const key of ['Tab', 'Shift+Tab']) {
    await filterButton(page, 'customer').focus();
    await page.keyboard.press('Enter');
    await expect(page.getByTestId('filter-text')).toBeFocused();
    await page.keyboard.press(key);
    await expect(page.getByTestId('filter-panel')).toHaveCount(0);
    await expect(filterButton(page, 'customer')).toBeFocused();
  }
});

test('a click elsewhere closes the filter, and the button toggles it', async ({ page }) => {
  await filterButton(page, 'total').click();
  await expect(page.getByTestId('filter-panel')).toBeVisible();
  await filterButton(page, 'total').click();
  await expect(page.getByTestId('filter-panel')).toHaveCount(0);
  await filterButton(page, 'total').click();
  await filterButton(page, 'id').click();
  await expect(page.getByTestId('filter-panel')).toHaveCount(1);
  await expect(page.getByTestId('filter-text')).toBeVisible();
  await page.locator('h1').click();
  await expect(page.getByTestId('filter-panel')).toHaveCount(0);
});

test('a date can be typed', async ({ page }) => {
  await filterButton(page, 'ordered').focus();
  await page.keyboard.press('Enter');
  await page.keyboard.type('03012026'); // month, day, year
  await expect(page.getByTestId('filter-from')).toHaveValue('2026-03-01');
  await page.keyboard.press('Tab'); // past the calendar button of the field
  await page.keyboard.press('Tab');
  await expect(page.getByTestId('filter-panel')).toBeVisible();
  await expect(page.getByTestId('filter-to')).toBeFocused();
  await page.keyboard.type('03022026');
  await expect(page.getByTestId('filter-to')).toHaveValue('2026-03-02');
  await expect(page.getByRole('button', { name: /^Remove filter/ })).toHaveText('Ordered: 1 Mar 2026 – 2 Mar 2026');
});

test('removes active filters and keeps the focus in the table', async ({ page }) => {
  await page.getByTestId('search').fill('berg');
  for (const [field, value] of [['customer', 'berg'], ['country', 'land']] as const) {
    await filterButton(page, field).click();
    await page.getByTestId('filter-text').fill(value);
    await page.keyboard.press('Escape');
  }
  const chips = page.getByRole('button', { name: /^Remove filter/ });
  await chips.first().focus();
  await page.keyboard.press('Enter');
  await expect(chips).toHaveCount(1);
  await expect(chips.first()).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.getByTestId('search')).toBeFocused();
  await page.getByTestId('filter-clear').focus();
  await page.keyboard.press('Enter');
  await expect(page.getByTestId('search')).toBeFocused();
  await expect(page.getByTestId('search')).toHaveValue('');
});

test('opens rows and keeps the focus on the button', async ({ page }) => {
  const order = row(page, 'ORD-00002').getByTestId('open-button');
  await order.focus();
  await page.keyboard.press('Enter');
  await expect(order).toBeFocused();
  await expect(rows(page, 1)).toHaveCount(3);
  await page.keyboard.press('Tab');
  await expect(sortButton(page, 'id', 1)).toBeFocused();
  const shipment = row(page, 'SHP-00002-1').getByTestId('open-button');
  await shipment.focus();
  await page.keyboard.press('Space');
  await expect(shipment).toBeFocused();
  await expect(rows(page, 2)).toHaveCount(2);
});

test('pages without losing the focus at the first and last page', async ({ page }) => {
  await page.getByTestId('page-last').focus();
  await page.keyboard.press('Enter');
  await expectTotal(page, 10000, '9,976–10,000 of 10,000');
  await expect(page.getByTestId('page-previous')).toBeFocused();
  await page.getByTestId('page-first').focus();
  await page.keyboard.press('Enter');
  await expect(page.getByTestId('page-next')).toBeFocused();
});

test('reaches every row of all of them', async ({ page }) => {
  await page.getByTestId('page-size').selectOption('all');
  await page.locator('data-table .viewport').focus();
  await page.keyboard.press('End');
  await expect(row(page, 'ORD-10000')).toBeInViewport();
  await page.keyboard.press('Home');
  await expect(row(page, 'ORD-00001')).toBeInViewport();

  // Tabbing from row to row brings new rows.
  await row(page, 'ORD-00002').getByTestId('open-button').focus();
  for (let i = 0; i < 40; i++) await page.keyboard.press('Tab');
  const focused = await page.evaluate(() =>
    document.querySelector('data-table')!.shadowRoot!.activeElement?.closest('tr')?.getAttribute('data-row-id'),
  );
  expect(focused! > 'ORD-00040').toBe(true);
});
