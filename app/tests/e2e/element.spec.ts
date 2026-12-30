// The element on its own, as an application would use it.
import { expect, test, type Page } from '@playwright/test';
import { filterButton, header, option, rows, sortButton } from './helpers.ts';

async function blank(page: Page, body = '<data-table></data-table>'): Promise<string[]> {
  const problems: string[] = [];
  page.on('pageerror', (error) => problems.push(String(error)));
  page.on('console', (message) => message.type() === 'error' && problems.push(message.text()));
  await page.route('**/blank', (route) =>
    route.fulfill({ contentType: 'text/html', body: `<!doctype html><link rel="icon" href="data:,">${body}` }),
  );
  await page.goto('/blank');
  return problems;
}

const load = (page: Page) => page.addScriptTag({ url: '/data-table.js', type: 'module' });

test('works as in the basic use', async ({ page }) => {
  const problems = await blank(page);
  await load(page);
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as any;
    table.columns = [
      { field: 'name', header: 'Name' },
      { field: 'price', header: 'Price', type: 'number' },
    ];
    table.rows = [
      { name: 'Desk lamp', price: 349 },
      { name: 'Notebook', price: 49 },
    ];
  });
  await expect(rows(page)).toHaveCount(2);
  await expect(page.getByTestId('cell')).toHaveText(['Desk lamp', '349', 'Notebook', '49']);
  await expect(page.getByTestId('open-button')).toHaveCount(0);
  await sortButton(page, 'price').click();
  await expect(page.getByTestId('cell')).toHaveText(['Notebook', '49', 'Desk lamp', '349']);
  expect(await page.evaluate(() => document.querySelector('data-table')!.shadowRoot!.mode)).toBe('open');
  expect(problems).toEqual([]);
});

test('takes properties and attributes that were set before it was defined', async ({ page }) => {
  await blank(page, '<data-table page-size="10" label="Numbers"></data-table>');
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as any;
    table.columns = [{ field: 'n', header: 'N', type: 'number' }];
    table.rows = Array.from({ length: 30 }, (_, n) => ({ n }));
  });
  await load(page);
  await expect(rows(page)).toHaveCount(10);
  await expect(page.getByRole('table', { name: 'Numbers' })).toBeVisible();
  await expect(page.getByTestId('page-size')).toHaveValue('10');
});

test('shows markup in values and headings as text', async ({ page }) => {
  await blank(page);
  await load(page);
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as any;
    const evil = '<img src=x onerror="window.pwned=1">';
    table.columns = [{ field: 'v', header: evil }, { field: 's', header: 'S', type: 'status' }];
    table.rows = [{ id: evil, v: evil, s: evil }];
  });
  await filterButton(page, 's').click();
  await page.getByTestId('filter-option').click();
  await expect(page.locator('img')).toHaveCount(0);
  expect(await page.evaluate(() => (window as any).pwned)).toBeUndefined();
});

test('reports changes, reads rows again and keeps what still applies', async ({ page }) => {
  const problems = await blank(page);
  await load(page);
  await page.evaluate(() => {
    const w = window as any;
    const table = document.querySelector('data-table') as any;
    w.events = [];
    table.addEventListener('querychange', (event: CustomEvent) => w.events.push(event.detail));
    w.data = [
      { key: 'a', colour: 'red' },
      { key: 'b', colour: 'blue' },
      { key: 'b', colour: 'blue' }, // the same key twice must not upset anything
    ];
    table.rowId = 'key';
    table.columns = [{ field: 'key', header: 'Key' }, { field: 'colour', header: 'Colour', type: 'status' }];
    table.rows = w.data;
  });
  await expect(rows(page)).toHaveCount(3);
  // Without a list, the choices are the values that occur.
  await filterButton(page, 'colour').click();
  await expect(page.getByTestId('filter-option')).toHaveCount(2);
  await option(page, 'blue').click();
  await expect(rows(page)).toHaveCount(2);
  expect(await page.evaluate(() => (window as any).events)).toEqual([
    { search: '', filters: [{ type: 'choices', field: 'colour', values: ['blue'] }], sort: null, page: 1, pageSize: 25 },
  ]);

  await page.evaluate(() => {
    const w = window as any;
    w.data.push({ key: 'c', colour: 'blue' });
    (document.querySelector('data-table') as any).reload();
  });
  await expect(rows(page)).toHaveCount(3);

  // A new column list with the same columns keeps the filter; without the column it goes.
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as any;
    table.columns = [{ field: 'colour', header: 'Hue', type: 'status' }, { field: 'key', header: 'Key' }];
  });
  await expect(header(page, 'colour')).toHaveText('Hue');
  await expect(rows(page)).toHaveCount(3);
  await page.evaluate(() => ((document.querySelector('data-table') as any).columns = [{ field: 'key', header: 'Key' }]));
  await expect(rows(page)).toHaveCount(4);
  await expect(page.getByTestId('filter-clear')).toBeHidden();
  expect(problems).toEqual([]);
});

test('can say that rows are on their way or could not be fetched', async ({ page }) => {
  await blank(page, '<data-table loading></data-table>');
  await load(page);
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as any;
    table.columns = [{ field: 'a', header: 'A' }];
    (window as any).retried = 0;
    table.addEventListener('retry', () => (window as any).retried++);
  });
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as any;
    table.loading = false;
    table.error = true;
  });
  await page.getByTestId('table-retry').click();
  expect(await page.evaluate(() => (window as any).retried)).toBe(1);
  await page.evaluate(() => ((document.querySelector('data-table') as any).error = false));
  await expect(page.getByTestId('table-empty')).toContainText('There are no rows.');
});

test('works after it was moved, and more than once on a page', async ({ page }) => {
  const problems = await blank(page, '<div id="a"><data-table></data-table></div><div id="b"></div><data-table></data-table>');
  await load(page);
  await page.addScriptTag({ url: '/data-table.js?again', type: 'module' });
  await page.evaluate(() => {
    for (const table of document.querySelectorAll('data-table') as any) {
      table.columns = [{ field: 'a', header: 'A' }];
      table.rows = [{ a: 'x' }, { a: 'y' }];
    }
    document.getElementById('b')!.append(document.querySelector('#a data-table')!);
  });
  await page.locator('#b').getByTestId('search').fill('y');
  await expect(page.locator('#b').getByTestId('row')).toHaveCount(1);
  await expect(rows(page)).toHaveCount(3);
  expect(problems).toEqual([]);
});

for (const [name, css] of Object.entries({
  block: '',
  flex: 'main { display: flex } data-table { flex: 1 }',
  grid: 'main { display: grid }',
  'centred flex column': 'main { display: flex; flex-direction: column; align-items: center }',
  float: 'main { float: left }',
})) {
  test(`fits its surroundings: ${name}`, async ({ page }) => {
    await page.setViewportSize({ width: 1600, height: 790 });
    await blank(page, `<style>body { margin: 0 } ${css}</style><main><data-table></data-table></main>`);
    await load(page);
    await page.evaluate(() => {
      const table = document.querySelector('data-table')!;
      table.columns = Array.from({ length: 6 }, (_, i) => ({ field: `c${i}`, header: `Column ${i}` }));
      table.rows = [Object.fromEntries(Array.from({ length: 6 }, (_, i) => [`c${i}`, 'a fairly long value here']))];
    });
    const width = async () => (await page.locator('data-table').boundingBox())!.width;
    await expect.poll(width).toBeGreaterThan(900);
    // With less room the table gets narrower and scrolls inside; the page does not.
    await page.setViewportSize({ width: 500, height: 790 });
    await expect.poll(width).toBeLessThanOrEqual(500);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(500);
  });
}

test('keeps the focus on a button when the rows are set again', async ({ page }) => {
  await blank(page);
  await load(page);
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as any;
    table.columns = [{ field: 'id', header: 'Id' }];
    table.nested = { field: 'parts', columns: [{ field: 'id', header: 'Part' }] };
    (window as any).data = [{ id: 'a', parts: [{ id: 'p' }] }, { id: 'b', parts: [{ id: 'q' }] }];
    table.rows = (window as any).data;
  });
  const button = page.getByTestId('row').nth(1).getByTestId('open-button');
  await button.focus();
  await page.evaluate(() => ((document.querySelector('data-table') as any).rows = [...(window as any).data]));
  await page.waitForTimeout(100);
  await expect(button).toBeFocused();
  // Also a heading of a nested table.
  await button.click();
  await sortButton(page, 'id', 1).focus();
  await page.evaluate(() => ((document.querySelector('data-table') as any).rows = [...(window as any).data]));
  await page.waitForTimeout(100);
  await expect(sortButton(page, 'id', 1)).toBeFocused();
});

test('names rows without an id by their first column, and fits statuses without a list', async ({ page }) => {
  await blank(page);
  await load(page);
  await page.evaluate(() => {
    const table = document.querySelector('data-table') as any;
    table.columns = [{ field: 'name', header: 'Name' }, { field: 's', header: 'S', type: 'status' }];
    table.nested = { field: 'parts', label: 'Parts', columns: [{ field: 'name', header: 'Part' }] };
    table.rows = [{ name: 'Lamp', s: 'Awaiting confirmation from the supplier', parts: [{ name: 'Bulb' }] }];
  });
  await page.getByRole('button', { name: 'Parts of Lamp' }).click();
  await expect(page.getByRole('table', { name: 'Parts of Lamp' })).toBeVisible();
  const cell = page.locator('[data-testid=cell][data-field=s]');
  expect(await cell.evaluate((element) => element.scrollWidth <= element.clientWidth)).toBe(true);
});
