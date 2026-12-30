/** Defects that a review found. */
import { readFileSync } from 'node:fs';
import { expect, test, type Page } from '@playwright/test';
import { demos, expectTotal, filterButton, open, openButton, option, rows, sortButton, sources } from './table.ts';

const pageHeight = (page: Page) => page.evaluate(() => document.documentElement.scrollHeight);

/** A page with nothing but the component, set up by `script`. */
async function openBare(page: Page, script: string): Promise<void> {
  await page.route('**/bare.html', (route) =>
    route.fulfill({
      contentType: 'text/html',
      body: `<!doctype html><html lang="en"><title>Bare</title><data-table></data-table>
        <script type="module" src="/data-table.js"></script>
        <script type="module">const table = document.querySelector('data-table'); ${script}</script>`,
    }),
  );
  await page.goto('/bare.html');
}

for (const size of ['25', '100', 'all']) {
  test(`opening the last row does not make the page longer, ${size} rows per page`, async ({ page }) => {
    await open(page, 'html', 'browser');
    await page.getByTestId('page-size').selectOption(size);
    await page.locator('data-table .scroll').evaluate((scroller) => (scroller.scrollTop = scroller.scrollHeight));
    const before = await pageHeight(page);
    await rows(page).getByTestId('open-button').last().click();
    await expect(rows(page, 1).first()).toBeAttached();
    expect(await pageHeight(page)).toBe(before);
  });
}

for (const source of sources) {
  test(`${source}: a year of five digits in a date filter is not a date`, async ({ page }) => {
    await open(page, 'html', source);
    await filterButton(page, 'ordered').click();
    await page.getByTestId('filter-from').evaluate((input: HTMLInputElement) => {
      input.value = '20266-03-01';
      input.dispatchEvent(new Event('input', { bubbles: true }));
    });
    await page.waitForTimeout(500);
    await expect(page.getByTestId('table-error')).toHaveCount(0);
    await expectTotal(page, 10000);
  });
}

test('a status without declared choices keeps its filter options with a server', async ({ page }) => {
  await openBare(
    page,
    `const all = [{ id: 1, status: 'New' }, { id: 2, status: 'Sent' }];
     table.columns = [{ field: 'id', header: 'Id' }, { field: 'status', header: 'Status', type: 'status' }];
     table.source = async (query) => {
       const chosen = query.filters[0]?.values;
       const rows = all.filter((row) => !chosen || chosen.includes(row.status));
       return { rows, total: rows.length };
     };`,
  );
  await expectTotal(page, 2);
  await filterButton(page, 'status').click();
  await option(page, 'New').click();
  await expectTotal(page, 1);
  await page.keyboard.press('Escape');
  await filterButton(page, 'status').click();
  await expect(page.getByTestId('filter-option')).toHaveCount(2);
  await expect(option(page, 'New')).toBeChecked();
  await option(page, 'Sent').click();
  await expectTotal(page, 2);
});

test('removing a filtered column goes back to the first page', async ({ page }) => {
  await openBare(
    page,
    `const columns = [{ field: 'name', header: 'Name' }, { field: 'price', header: 'Price', type: 'number' }];
     table.columns = columns;
     table.rows = Array.from({ length: 100 }, (_, i) => ({ name: 'Row ' + i, price: i }));
     window.dropPrice = () => (table.columns = [columns[0]]);`,
  );
  await filterButton(page, 'price').click();
  await page.getByTestId('filter-from').fill('0');
  await page.keyboard.press('Escape');
  await page.getByTestId('page-next').click();
  await expect(page.getByTestId('page-info')).toHaveText('26–50 of 100');
  await page.evaluate(() => (window as unknown as { dropPrice: () => void }).dropPrice());
  await expect(page.getByTestId('page-info')).toHaveText('1–25 of 100');
});

test('the rows do not jump while scrolling up past a row that was opened before', async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('all');
  await openButton(page, 'ORD-00002').click();
  await openButton(page, 'SHP-00002-1').click();
  await sortButton(page, 'total').click();

  const orders = JSON.parse(readFileSync(new URL('../../data/orders.json', import.meta.url), 'utf8')) as {
    id: string;
    total: number;
  }[];
  const position = [...orders].sort((a, b) => a.total - b.total).findIndex((one) => one.id === 'ORD-00002');

  // Start below the open row, far enough that it is not drawn, and go up past it.
  const worst = await page.evaluate(async (position) => {
    const root = document.querySelector('data-table')!.shadowRoot!;
    const scroller = root.querySelector<HTMLElement>('.scroll')!;
    const frame = () => new Promise((done) => requestAnimationFrame(() => setTimeout(done)));
    scroller.scrollTop = (position + 35) * 40;
    await frame();
    await frame();
    let worst = 0;
    for (let step = 0; step < 60; step++) {
      const box = scroller.getBoundingClientRect();
      const row = [...root.querySelectorAll<HTMLElement>('tr[data-level="0"]')].find(
        (one) => one.getBoundingClientRect().top > box.top + 200,
      )!;
      const before = row.getBoundingClientRect().top;
      scroller.scrollTop -= 40;
      await frame();
      await frame();
      worst = Math.max(worst, Math.abs(row.getBoundingClientRect().top - before - 40));
    }
    return worst;
  }, position);
  expect(worst).toBeLessThan(2);
  await expect(rows(page, 1)).toHaveCount(3);
});

test('a long page numbers its rows for screen readers, with the open nested tables', async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('all');
  const table = page.locator('data-table table.main');
  const numbers = () =>
    table
      .locator(':scope > tbody > tr:not([aria-hidden])')
      .evaluateAll((all) => all.map((one) => Number(one.getAttribute('aria-rowindex'))));
  const consecutive = async () => {
    const found = await numbers();
    expect(found).toEqual(found.map((_, i) => found[0]! + i));
  };

  await openButton(page, 'ORD-00002').click();
  await expect(table).toHaveAttribute('aria-rowcount', '10002');
  await consecutive();
  await openButton(page, 'ORD-00004').click();
  await expect(table).toHaveAttribute('aria-rowcount', '10003');
  await consecutive();

  await page.locator('data-table .scroll').evaluate((scroller) => (scroller.scrollTop = scroller.scrollHeight));
  await expect.poll(async () => (await numbers()).at(-1)).toBe(10003);
  await consecutive();

  await page.locator('data-table .scroll').evaluate((scroller) => (scroller.scrollTop = 0));
  await openButton(page, 'ORD-00002').click();
  await expect(table).toHaveAttribute('aria-rowcount', '10002');
  await consecutive();
});

for (const demo of demos) {
  test(`${demo}: a server that never answers gives the error state`, async ({ page, browserName }) => {
    test.skip(browserName !== 'chromium', 'The time limit is the same in every browser, and takes long.');
    test.setTimeout(90_000);
    await open(page, demo, 'server');
    // The request is taken and never answered.
    await page.route('**/api/orders', () => {});
    await sortButton(page, 'total').click();
    await expect(page.getByTestId('table-loading')).toBeVisible();
    await expect(page.getByTestId('table-error')).toBeVisible({ timeout: 40_000 });
    await expect(page.getByTestId('table-loading')).toHaveCount(0);
    await page.unroute('**/api/orders');
    await page.getByTestId('table-retry').click();
    await expect(rows(page).first()).toBeVisible();
    await expect(page.getByTestId('table-error')).toHaveCount(0);
  });
}
