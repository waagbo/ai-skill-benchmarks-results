import { expect, test, type Page } from '@playwright/test';
import { openTable, readQuery, setProperties } from './support/page.js';

const columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
  { field: 'day', header: 'Day', type: 'date' },
  { field: 'state', header: 'State', type: 'status', choices: [{ value: 'New' }, { value: 'Done' }] },
];
const rows = [
  { name: 'Lamp', price: 10, day: '2026-01-05', state: 'New' },
  { name: 'Book', price: 20, day: '2026-02-05', state: 'Done' },
  { name: 'Desk', price: -5, day: null, state: 'Done' },
];
const names = (page: Page) => page.locator('[data-testid="cell"][data-field="name"]');
const filterButton = (page: Page, field: string) =>
  page.locator(`[data-testid="header"][data-field="${field}"]`).getByTestId('filter-button');
const panel = (page: Page) => page.getByTestId('filter-panel');

test.beforeEach(async ({ page }) => openTable(page, { columns, rows }));

test('filters by text that a column contains, at once', async ({ page }) => {
  await expect(panel(page)).toHaveCount(0);
  await filterButton(page, 'name').click();
  await expect(page.getByTestId('filter-text')).toBeFocused();
  await expect(filterButton(page, 'name')).toHaveAttribute('aria-expanded', 'true');

  await page.keyboard.type('OO');
  await expect(names(page)).toHaveText(['Book']);
  await expect(filterButton(page, 'name')).toHaveAccessibleName('Filter Name (active)');
});

test('filters by any of the chosen values', async ({ page }) => {
  await filterButton(page, 'state').click();
  const option = (value: string) => page.locator(`[data-testid="filter-option"][data-value="${value}"]`);

  await option('New').click();
  await expect(names(page)).toHaveText(['Lamp']);
  await option('Done').click();
  await expect(names(page)).toHaveText(['Lamp', 'Book', 'Desk']);
  await option('New').click();
  await expect(names(page)).toHaveText(['Book', 'Desk']);
});

test('filters numbers and dates by a range with both ends included', async ({ page }) => {
  await filterButton(page, 'price').click();
  await page.getByTestId('filter-from').fill('10');
  await page.getByTestId('filter-to').fill('20');
  await expect(names(page)).toHaveText(['Lamp', 'Book']);
  await page.getByTestId('filter-from').fill('');
  await page.getByTestId('filter-to').fill('-5');
  await expect(names(page)).toHaveText(['Desk']);
  await page.getByTestId('filter-to').fill('');

  await filterButton(page, 'day').click();
  await expect(panel(page)).toHaveCount(1);
  await page.getByTestId('filter-from').fill('2026-02-05');
  await expect(names(page)).toHaveText(['Book']);
});

test('ignores a number that is only half typed', async ({ page }) => {
  await filterButton(page, 'price').click();
  await page.getByTestId('filter-from').pressSequentially('15');
  await expect(names(page)).toHaveText(['Book']);
  await page.getByTestId('filter-from').press('End');
  await page.keyboard.type('e');
  await page.waitForTimeout(150);
  await expect(names(page)).toHaveText(['Book']);
  await expect(page.getByTestId('filter-from')).toHaveJSProperty('validity.badInput', true);
});

test('holds no year of more than four digits in a date filter', async ({ page }) => {
  await filterButton(page, 'day').click();
  // Month, day, and a year with one digit too many.
  for (const part of ['03', '01', '20266']) await page.keyboard.type(part);

  // A server takes no other year, and would answer with an error.
  await expect(page.getByTestId('filter-from')).toHaveValue(/^(\d{4}-\d{2}-\d{2})?$/);
});

test('closes with Escape, returning focus, and with a click outside', async ({ page }) => {
  await filterButton(page, 'name').click();
  await page.keyboard.press('Escape');
  await expect(panel(page)).toHaveCount(0);
  await expect(filterButton(page, 'name')).toBeFocused();
  await expect(filterButton(page, 'name')).toHaveAttribute('aria-expanded', 'false');

  await page.keyboard.press('Enter');
  await expect(panel(page)).toBeVisible();
  await page.getByTestId('page-info').click();
  await expect(panel(page)).toHaveCount(0);

  await filterButton(page, 'name').click();
  await filterButton(page, 'name').click();
  await expect(panel(page)).toHaveCount(0);
});

test('still closes with Escape after a click on the panel itself', async ({ page }) => {
  for (const target of [panel(page).locator('.title'), panel(page)]) {
    await filterButton(page, 'state').click();
    await target.click({ position: { x: 3, y: 3 } });
    await page.keyboard.press('Escape');

    await expect(panel(page)).toHaveCount(0);
    await expect(filterButton(page, 'state')).toBeFocused();
  }

  await filterButton(page, 'state').click();
  await panel(page).click({ position: { x: 3, y: 3 } });
  await page.keyboard.press('Shift+Tab');
  await expect(filterButton(page, 'state')).toBeFocused();
});

test('lets Tab pass through the panel as if it followed its button', async ({ page }) => {
  await filterButton(page, 'price').click();
  await page.keyboard.press('Tab');
  await expect(page.getByTestId('filter-to')).toBeFocused();
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Shift+Tab');
  await expect(filterButton(page, 'price')).toBeFocused();

  await page.getByTestId('filter-to').press('Tab');
  await expect(panel(page)).toHaveCount(0);
  await expect(page.locator('[data-field="day"]').getByTestId('sort-button')).toBeFocused();
});

test('is not clipped by the table, also when there are no rows', async ({ page }) => {
  await setProperties(page, { rows: [] });
  await filterButton(page, 'state').click();

  const covered = await panel(page).evaluate((element) => {
    const { left, right, top, bottom } = element.getBoundingClientRect();
    const root = element.getRootNode() as ShadowRoot;
    return [
      [left + 3, top + 3],
      [right - 3, bottom - 3],
    ].every(([x, y]) => element.contains(root.elementFromPoint(x as number, y as number)));
  });
  expect(covered).toBe(true);
  await expect(panel(page)).toBeInViewport({ ratio: 1 });
});

test('shows a filter that the application sets', async ({ page }) => {
  await setProperties(page, { query: { filters: [{ field: 'price', type: 'range', from: 10, to: null }] } });
  await filterButton(page, 'price').click();

  await expect(page.getByTestId('filter-from')).toHaveValue('10');
  await expect(page.getByTestId('filter-to')).toHaveValue('');
  expect(await readQuery(page)).toMatchObject({ filters: [{ field: 'price', from: 10, to: null }] });
});
