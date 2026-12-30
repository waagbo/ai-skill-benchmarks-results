import { expect, test, type Page } from '@playwright/test';
import { violations } from './support/axe.js';
import { openTable, setProperties } from './support/page.js';

const columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
  { field: 'state', header: 'State', type: 'status', choices: [{ value: 'New', color: '#8a94a3' }] },
];
const nested = { field: 'parts', label: 'Parts', columns: [{ field: 'code', header: 'Code' }] };
const rows = [{ id: '1', name: 'Lamp', price: 1, state: 'New', parts: [{ id: 'a', code: 'A' }] }];

const LIGHT = 'rgb(255, 255, 255)';
const DARK = 'rgb(22, 27, 34)';
const background = (page: Page, part = 'frame') =>
  page.locator(`[part="${part}"]`).evaluate((element) => getComputedStyle(element).backgroundColor);

test.beforeEach(async ({ page }) => openTable(page, { columns, nested, rows, label: 'Things' }));

test('follows the operating system, also while the page is open', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light' });
  expect(await background(page)).toBe(LIGHT);
  await page.emulateMedia({ colorScheme: 'dark' });
  expect(await background(page)).toBe(DARK);
});

test('can be fixed to light or dark, filter panel included', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light' });
  await setProperties(page, { theme: 'dark' });
  await page.getByTestId('filter-button').first().click();
  expect(await background(page)).toBe(DARK);
  expect(await background(page, 'filter-panel')).toBe(DARK);

  await page.emulateMedia({ colorScheme: 'dark' });
  await page.locator('data-table').evaluate((table) => table.setAttribute('theme', 'light'));
  await expect.poll(() => background(page)).toBe(LIGHT);
  await setProperties(page, { theme: 'auto' });
  await expect.poll(() => background(page)).toBe(DARK);
});

test('takes colours, sizes and part styles from the application', async ({ page }) => {
  await page.addStyleTag({
    content: `
      data-table { --data-table-background: rgb(1, 2, 3); --data-table-row-height: 60px; }
      data-table::part(cell) { font-style: italic; }`,
  });
  for (const colorScheme of ['light', 'dark'] as const) {
    await page.emulateMedia({ colorScheme });
    expect(await background(page)).toBe('rgb(1, 2, 3)');
  }
  await expect(page.getByTestId('cell').first()).toHaveCSS('font-style', 'italic');
  expect((await page.getByTestId('row').boundingBox())?.height).toBe(60);
});

test('gives the checkboxes of a filter the accent of the application', async ({ page }) => {
  await page.addStyleTag({ content: 'data-table { --data-table-accent: rgb(1, 2, 3) }' });
  await page.locator('[data-field="state"] [data-testid="filter-button"]').click();

  await expect(page.getByTestId('filter-option')).toHaveCSS('accent-color', 'rgb(1, 2, 3)');
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`has no accessibility violations in ${colorScheme}`, async ({ page }) => {
    await page.emulateMedia({ colorScheme });
    // The page behind a table is the application's; it is given the matching colour here.
    // Stated colours: axe would otherwise take the dark page of Firefox to be white.
    await page.addStyleTag({
      content: `:root { color-scheme: light dark } body { background: Canvas; color: CanvasText }
        h1 { font-size: 20px }`,
    });
    await page.evaluate(() => document.querySelector('main')?.prepend(document.createElement('h1')));
    await page.locator('h1').evaluate((heading) => (heading.textContent = 'Test'));

    await page.getByTestId('open-button').click();
    expect(await violations(page)).toEqual([]);

    await setProperties(page, { query: { search: 'lamp' } });
    await page.locator('[data-field="state"] [data-testid="filter-button"]').click();
    await page.getByTestId('filter-option').check();
    expect(await violations(page)).toEqual([]);

    await page.keyboard.press('Escape');
    await setProperties(page, { query: { search: 'nothing' } });
    expect(await violations(page)).toEqual([]);
  });
}
