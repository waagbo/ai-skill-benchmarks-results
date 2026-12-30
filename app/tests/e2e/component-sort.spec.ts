import { expect, test } from '@playwright/test';
import { allOrders, header, ids, mount, sortBy } from './fixture.ts';

const small = allOrders.slice(0, 8);

test('a heading sorts ascending, then descending, then not at all', async ({ page }) => {
  await mount(page, { rows: small });
  const original = await ids(page);
  await sortBy(page, 'total');
  await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'ascending');
  const ascending = await ids(page);
  expect(ascending).not.toEqual(original);
  await sortBy(page, 'total');
  await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'descending');
  expect(await ids(page)).toEqual([...ascending].reverse());
  await sortBy(page, 'total');
  await expect(header(page, 'total')).not.toHaveAttribute('aria-sort');
  expect(await ids(page)).toEqual(original);
});

test('Shift-click sorts by several columns, and each heading shows and says its place', async ({ page }) => {
  await mount(page, { rows: small });
  await sortBy(page, 'country');
  await expect(header(page, 'country')).toHaveText('Country');
  await sortBy(page, 'total', { modifiers: ['Shift'] });
  await sortBy(page, 'total', { modifiers: ['Shift'] });
  await expect(header(page, 'country')).toHaveAttribute('aria-sort', 'ascending');
  await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'descending');
  await expect(header(page, 'country').locator('.place')).toHaveText('1');
  await expect(header(page, 'total').locator('.place')).toHaveText('2');
  await expect(header(page, 'total').getByTestId('sort-button')).toHaveAccessibleName('Total, sort priority 2');
  await expect(page.getByRole('columnheader', { name: 'Total, sort priority 2' })).toBeVisible();
  await sortBy(page, 'total', { modifiers: ['Shift'] });
  await expect(header(page, 'total')).not.toHaveAttribute('aria-sort');
  await expect(header(page, 'country')).toHaveText('Country');
});

for (const key of ['Enter', 'Space']) {
  test(`Shift+${key} on a sort button adds a column`, async ({ page }) => {
    await mount(page, { rows: small });
    await header(page, 'country').getByTestId('sort-button').press(key);
    await header(page, 'total').getByTestId('sort-button').press(`Shift+${key}`);
    await expect(header(page, 'country')).toHaveAttribute('aria-sort', 'ascending');
    await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'ascending');
  });
}

test('sorting shows the first page', async ({ page }) => {
  await mount(page);
  await page.locator('data-table').evaluate((t: any) => (t.page = 2));
  await expect(page.getByTestId('page-info')).toHaveText('26–50 of 60');
  await sortBy(page, 'total');
  await expect(page.getByTestId('page-info')).toHaveText('1–25 of 60');
});

test('a sort button keeps the focus while its column is sorted', async ({ page }) => {
  await mount(page, { rows: small });
  const button = header(page, 'total').getByTestId('sort-button');
  await button.press('Enter');
  await button.press('Enter');
  await expect(button).toBeFocused();
  await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'descending');
});

test('a click anywhere on a heading sorts, but not one on its filter button', async ({ page }) => {
  await mount(page, { rows: small });
  await header(page, 'customer').click({ position: { x: 3, y: 3 } });
  await expect(header(page, 'customer')).toHaveAttribute('aria-sort', 'ascending');
  await header(page, 'country').click({ position: { x: 3, y: 3 }, modifiers: ['Shift'] });
  await expect(header(page, 'country')).toHaveAttribute('aria-sort', 'ascending');
  await header(page, 'total').getByTestId('filter-button').click();
  await page.getByTestId('filter-from').click();
  await expect(header(page, 'total')).not.toHaveAttribute('aria-sort');
});

test('a click on the sort mark itself sorts once', async ({ page }) => {
  await mount(page, { rows: small });
  for (const direction of ['ascending', 'descending']) {
    await header(page, 'total').locator('.mark').click();
    await expect(header(page, 'total')).toHaveAttribute('aria-sort', direction);
  }
});
