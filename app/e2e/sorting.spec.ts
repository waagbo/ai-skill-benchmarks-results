import { expect, test, type Page } from '@playwright/test';
import { openTable, readQuery } from './support/page.js';

const columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
];
const rows = [
  { name: 'Lamp', price: 2 },
  { name: 'Book', price: 1 },
  { name: 'Desk', price: 2 },
  { name: 'Ärm', price: null },
];

const header = (page: Page, field: string) => page.locator(`[data-testid="header"][data-field="${field}"]`);
const sortButton = (page: Page, field: string) => header(page, field).getByTestId('sort-button');
const names = (page: Page) => page.locator('[data-testid="cell"][data-field="name"]');

test.beforeEach(async ({ page }) => openTable(page, { columns, rows }));

test('a click steps through ascending, descending and the original order', async ({ page }) => {
  await sortButton(page, 'name').click();
  await expect(names(page)).toHaveText(['Ärm', 'Book', 'Desk', 'Lamp']);
  await expect(header(page, 'name')).toHaveAttribute('aria-sort', 'ascending');
  await expect(header(page, 'name')).toHaveText('Name');

  await sortButton(page, 'name').click();
  await expect(names(page)).toHaveText(['Lamp', 'Desk', 'Book', 'Ärm']);
  await expect(header(page, 'name')).toHaveAttribute('aria-sort', 'descending');

  await sortButton(page, 'name').click();
  await expect(names(page)).toHaveText(['Lamp', 'Book', 'Desk', 'Ärm']);
  await expect(header(page, 'name')).not.toHaveAttribute('aria-sort');
});

test('shift and click sorts by several columns and numbers the headings', async ({ page }) => {
  await sortButton(page, 'price').click();
  await sortButton(page, 'name').click({ modifiers: ['Shift'] });

  await expect(names(page)).toHaveText(['Book', 'Desk', 'Lamp', 'Ärm']);
  await expect(sortButton(page, 'price')).toHaveAccessibleName('Price, sort order 1 of 2');
  await expect(sortButton(page, 'name')).toHaveAccessibleName('Name, sort order 2 of 2');
  await expect(header(page, 'name')).toHaveAttribute('aria-sort', 'ascending');
  await expect(header(page, 'price')).toHaveAttribute('aria-sort', 'ascending');

  await sortButton(page, 'name').click();
  expect(await readQuery(page)).toMatchObject({ sort: [{ field: 'name', direction: 'descending' }] });
  await expect(sortButton(page, 'name')).toHaveAccessibleName('Name');
});

for (const key of ['Enter', 'Space']) {
  test(`${key} sorts, and with Shift adds a column, keeping focus`, async ({ page }) => {
    await sortButton(page, 'price').press(key);
    await sortButton(page, 'name').press(`Shift+${key}`);

    expect(await readQuery(page)).toMatchObject({
      sort: [
        { field: 'price', direction: 'ascending' },
        { field: 'name', direction: 'ascending' },
      ],
    });
    await expect(sortButton(page, 'name')).toBeFocused();
  });
}

test('adds a column when the browser leaves Shift out of the click of a key press, as Firefox does', async ({
  page,
}) => {
  await sortButton(page, 'price').click();
  await sortButton(page, 'name').evaluate((button: HTMLElement) => {
    button.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', shiftKey: true, bubbles: true }));
    button.click();
    button.dispatchEvent(new KeyboardEvent('keyup', { key: 'Enter', shiftKey: true, bubbles: true }));
  });

  expect(await readQuery(page)).toMatchObject({ sort: [{ field: 'price' }, { field: 'name' }] });

  // A click made by a script later, with no key held, sorts by that column alone.
  await sortButton(page, 'name').evaluate((button: HTMLElement) => {
    button.dispatchEvent(new KeyboardEvent('keyup', { key: 'Shift', shiftKey: false, bubbles: true }));
    button.click();
  });
  await expect(header(page, 'price')).not.toHaveAttribute('aria-sort');
});

test('tells the application the whole query when the user sorts', async ({ page }) => {
  const detail = page.evaluate(
    () =>
      new Promise((resolve) =>
        document.addEventListener('data-table-query-change', (event) => resolve(event.detail), {
          once: true,
        }),
      ),
  );
  await sortButton(page, 'name').click();

  expect(await detail).toEqual({
    search: '',
    filters: [],
    sort: [{ field: 'name', direction: 'ascending' }],
    page: 1,
    pageSize: 25,
  });
});
