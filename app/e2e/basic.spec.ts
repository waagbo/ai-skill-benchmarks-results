import { expect, test } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { loadComponent, openBlankPage } from './support/page.js';

const task = readFileSync(new URL('../TASK.md', import.meta.url), 'utf8');
/** The basic use as TASK.md has it, word for word. */
const BASIC_USE = /```js\r?\n([\s\S]*?)```/.exec(task)?.[1] as string;

// The component is a module and so runs late: a plain script uses the element before it is defined.
for (const type of ['text/javascript', 'module']) {
  test(`runs the basic use of TASK.md word for word, in a ${type} script`, async ({ page }) => {
    const errors: string[] = [];
    page.on('pageerror', (error) => errors.push(error.message));
    await openBlankPage(
      page,
      `<data-table></data-table>
      <script type="module" src="/data-table.js"></script>
      <script type="${type}">${BASIC_USE}</script>`,
    );

    await expect(page.getByTestId('cell')).toHaveText(['Desk lamp', '349', 'Notebook', '49']);
    expect(errors).toEqual([]);
  });
}

test('shows columns and rows set as in the basic use', async ({ page }) => {
  await openBlankPage(page);
  await loadComponent(page);
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as HTMLElement & { columns: unknown; rows: unknown };
    table.columns = [
      { field: 'name', header: 'Name' },
      { field: 'price', header: 'Price', type: 'number' },
    ];
    table.rows = [
      { name: 'Desk lamp', price: 349 },
      { name: 'Fish <b>&</b> Chips', price: 49 },
    ];
  });

  await expect(page.getByTestId('header')).toHaveText(['Name', 'Price']);
  await expect(page.getByTestId('header').first()).toHaveAttribute('data-field', 'name');
  await expect(page.getByTestId('header').first()).toHaveAttribute('data-level', '0');
  await expect(page.getByTestId('row')).toHaveCount(2);
  await expect(page.getByTestId('row').first()).toHaveAttribute('data-level', '0');
  await expect(page.getByTestId('cell')).toHaveText(['Desk lamp', '349', 'Fish <b>&</b> Chips', '49']);
  await expect(page.getByTestId('cell').nth(1)).toHaveAttribute('data-field', 'price');
  expect(await page.evaluate(() => document.querySelector('data-table')?.shadowRoot?.mode)).toBe('open');
});

test('keeps properties that were set before the element was defined', async ({ page }) => {
  await openBlankPage(page);
  await page.evaluate(() => {
    Object.assign(document.querySelector('data-table') as object, {
      columns: [{ field: 'name', header: 'Name' }],
      rows: [{ name: 'Early' }],
    });
  });
  await loadComponent(page);

  await expect(page.getByTestId('cell')).toHaveText(['Early']);
});

// As with any element: what a script sets wins over what the markup says, whenever the script ran.
test('keeps what a script set over the attributes, also before the element was defined', async ({ page }) => {
  await openBlankPage(
    page,
    `<data-table page-size="10" label="From the markup" theme="light"></data-table>
     <data-table page-size="10"></data-table>`,
  );
  await page.evaluate(() => {
    const [set, restored] = document.querySelectorAll('data-table');
    const columns = [{ field: 'name', header: 'Name' }];
    Object.assign(set as object, { columns, rows: [], pageSize: 50, label: 'From a script', theme: 'dark' });
    // As an application does that restores what it saved.
    Object.assign(restored as object, { columns, rows: [], query: { pageSize: 100 } });
  });
  await loadComponent(page);

  const size = page.getByTestId('page-size');
  await expect(size.nth(0)).toHaveValue('50');
  await expect(size.nth(1)).toHaveValue('100');
  await expect(page.getByRole('table').first()).toHaveAccessibleName('From a script');
  await expect(page.locator('[part="frame"]').first()).toHaveCSS('background-color', 'rgb(22, 27, 34)');

  // An attribute set from then on counts as usual.
  await page
    .locator('data-table')
    .first()
    .evaluate((table) => table.setAttribute('page-size', '25'));
  await expect(size.nth(0)).toHaveValue('25');
});

test('can be loaded twice', async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  await openBlankPage(page);
  await loadComponent(page);
  await page.addScriptTag({ url: '/data-table.js?again', type: 'module' });

  expect(errors).toEqual([]);
});
