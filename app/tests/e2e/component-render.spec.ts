import { expect, test } from '@playwright/test';
import { header, main, mount, open } from './fixture.ts';

test('the basic use of TASK.md shows two rows, in rows without an id', async ({ page }) => {
  await open(page);
  await page.evaluate(() => {
    document.body.innerHTML = '<data-table></data-table>';
    const table = document.querySelector('data-table') as unknown as { columns: unknown; rows: unknown };
    table.columns = [
      { field: 'name', header: 'Name' },
      { field: 'price', header: 'Price', type: 'number' },
    ];
    table.rows = [
      { name: 'Desk lamp', price: 349 },
      { name: 'Notebook', price: 49 },
    ];
  });
  await expect(main(page)).toHaveCount(2);
  await expect(main(page).first().getByTestId('cell')).toHaveText(['Desk lamp', '349']);
  await expect(page.getByTestId('open-button')).toHaveCount(0);
  await expect(page.getByTestId('page-info')).toHaveText('1–2 of 2');
});

test('properties set before the element is defined still count', async ({ page }) => {
  await page.route('http://early.test/**', async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === '/data-table.js') {
      await new Promise(done => setTimeout(done, 300));
      return route.fulfill({ path: 'packages/data-table/dist/data-table.js', contentType: 'text/javascript' });
    }
    if (path === '/early.js') {
      return route.fulfill({
        contentType: 'text/javascript',
        body: `const t = document.querySelector('data-table'); t.columns = [{ field: 'name', header: 'Name' }]; t.rows = [{ name: 'Early' }];`,
      });
    }
    return route.fulfill({ contentType: 'text/html', body: '<data-table></data-table><script src="/early.js"></script><script type="module" src="/data-table.js"></script>' });
  });
  await page.goto('http://early.test/');
  await expect(main(page)).toHaveText(['Early']);
});

test('cells are formatted by the type of their column', async ({ page }) => {
  await mount(page);
  await expect(main(page)).toHaveCount(25);
  const second = main(page).nth(1);
  await expect(second).toHaveAttribute('data-row-id', 'ORD-00002');
  await expect(second.getByTestId('cell')).toHaveText(['ORD-00002', 'Nordby Toys', 'Iceland', 'Shipped', '8 Jun 2026', '–', '24,894.50']);
  await expect(header(page, 'total')).toHaveText('Total');
  await expect(second.locator('[data-field="total"]')).toHaveCSS('text-align', 'right');
});

test('a value with markup shows as written', async ({ page }) => {
  await mount(page);
  await expect(main(page).nth(6).locator('[data-field="customer"]')).toHaveText('Fish <b>&</b> Chips');
  await expect(page.locator('data-table b')).toHaveCount(0);
});

test('a status has a dot in its colour beside its name', async ({ page }) => {
  await mount(page);
  const dot = main(page).nth(1).locator('[data-field="status"] [aria-hidden="true"]');
  await expect(dot).toHaveCSS('background-color', 'rgb(47, 125, 225)');
});

test('a long text stays on one line and ends in an ellipsis', async ({ page }) => {
  await mount(page, { columns: [{ field: 'name', header: 'Name', width: 120 }, { field: 'other', header: 'Other' }], rows: [{ name: 'long words '.repeat(40), other: 'x' }, { name: 'short', other: 'y' }] });
  const [long, short] = await main(page).evaluateAll(rows => rows.map(r => r.getBoundingClientRect().height));
  expect(long).toBe(short);
  await expect(main(page).first().locator('[data-field="name"]')).toHaveCSS('text-overflow', 'ellipsis');
});

test('a locale of the application formats cells and page info', async ({ page }) => {
  await mount(page);
  await page.locator('data-table').evaluate(t => t.setAttribute('locale', 'da-DK'));
  await expect(main(page).nth(1).locator('[data-field="total"]')).toHaveText('24.894,50');
  await expect(page.getByTestId('page-info')).toHaveText('1–25 of 60');
  await expect(header(page, 'total')).toHaveText('Total');
});
