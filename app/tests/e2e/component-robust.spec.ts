// Things that an application or a user can do that the happy path does not.
import { expect, test } from '@playwright/test';
import { allOrders, header, ids, main, mount, open, sortBy } from './fixture.ts';

const info = (page: import('@playwright/test').Page) => page.getByTestId('page-info');

test('an application that writes the page back does not keep a new search on the old page', async ({ page }) => {
  await mount(page, { rows: allOrders.slice(0, 200) });
  await page.locator('data-table').evaluate(t => t.addEventListener('view-change', (e: any) => ((t as any).page = e.detail.page)));
  await page.getByTestId('page-next').click();
  await page.getByTestId('page-next').click();
  await page.getByTestId('search').fill('a');
  await expect(info(page)).toContainText('1–25 of');
});

test('an impossible date shows as missing and breaks nothing', async ({ page }) => {
  await mount(page, { columns: [{ field: 'd', header: 'Day', type: 'date' }], rows: [{ d: '0000-00-00' }, { d: '2026-02-30' }, { d: '2026-03-13' }] });
  await page.locator('data-table').evaluate((t: any) => (t.locale = 'da-DK'));
  await expect(main(page)).toHaveText(['–', '–', /13/]);
});

test('the server is asked only for filters that it can read', async ({ page }) => {
  await open(page);
  await page.evaluate(() => {
    const table = document.createElement('data-table') as any;
    table.columns = [
      { field: 'n', header: 'N', type: 'number' },
      { field: 'd', header: 'D', type: 'date' },
      { field: 't', header: 'T' },
      { field: 'e', header: 'E', type: 'number' },
    ];
    table.filters = { n: { from: '5000', to: null, text: 'x' }, d: { from: '2026-01-01T00:00:00', to: '' }, t: { text: 'a', from: 1 }, e: { to: '' } };
    table.loadRows = async (view: unknown) => {
      (window as any).asked = view;
      return { rows: [], total: 0 };
    };
    document.body.append(table);
  });
  await expect.poll(() => page.evaluate(() => (window as any).asked?.filters)).toEqual({ n: { from: 5000 }, d: { from: '2026-01-01' }, t: { text: 'a' } });
});

test('the focus does not move to another row with the same number when the rows are replaced', async ({ page }) => {
  await mount(page, {
    columns: [{ field: 'id', header: 'Id' }],
    rows: [],
  });
  await page.locator('data-table').evaluate((t: any) => {
    t.nested = { field: 'kids', columns: [{ field: 'id', header: 'Kid' }], nested: { field: 'kids', columns: [{ field: 'id', header: 'Grandkid' }] } };
    t.rows = [{ id: 1, kids: [{ id: 2, kids: [{ id: 3 }] }] }, { id: 2, kids: [{ id: 4 }] }];
  });
  await main(page).first().getByTestId('open-button').click();
  const second = main(page).nth(1).getByTestId('open-button');
  await second.focus();
  await page.locator('data-table').evaluate((t: any) => (t.rows = structuredClone(t.rows)));
  await expect(second).toBeFocused();
});

test('Shift+Tab never leaves the focus under the column headings', async ({ page }) => {
  await mount(page, { rows: allOrders.slice(0, 25), css: 'data-table { height: 450px; }' });
  await page.getByRole('region', { name: 'Table rows' }).evaluate(s => (s.scrollTop = 400));
  const buttons = main(page).getByTestId('open-button');
  await buttons.nth(9).focus();
  const headBottom = await page.getByTestId('header').first().evaluate(h => h.getBoundingClientRect().bottom);
  for (let i = 0; i < 6; i++) {
    await page.keyboard.press('Shift+Tab');
    const top = await page.locator('data-table').evaluate(t => t.shadowRoot!.activeElement!.getBoundingClientRect().top);
    expect(top).toBeGreaterThanOrEqual(headBottom - 1);
  }
});

test('two rows with the same id can each be opened', async ({ page }) => {
  await mount(page, { columns: [{ field: 'id', header: 'Id' }], rows: [] });
  await page.locator('data-table').evaluate((t: any) => {
    t.nested = { field: 'kids', columns: [{ field: 'id', header: 'Kid' }] };
    t.rows = [{ id: 'A', kids: [{ id: 'first' }] }, { id: 'A', kids: [{ id: 'second' }] }];
  });
  await main(page).first().getByTestId('open-button').click();
  await main(page).nth(1).getByTestId('open-button').click();
  await expect(main(page).nth(1).getByTestId('open-button')).toHaveAttribute('aria-expanded', 'true');
  expect(await ids(page, 1)).toEqual(['first', 'second']);
});

test('empty places among rows and child rows are passed over', async ({ page }) => {
  await mount(page, { columns: [{ field: 'id', header: 'Id' }], rows: [] });
  await page.locator('data-table').evaluate((t: any) => {
    t.nested = { field: 'kids', columns: [{ field: 'id', header: 'Kid' }] };
    t.rows = [null, { id: 'A', kids: [null] }, { id: 'B', kids: [null, { id: 'b' }] }];
  });
  await expect(main(page)).toHaveText(['A', 'B']);
  await expect(page.getByTestId('open-button')).toHaveCount(1);
  await page.getByTestId('search').fill('b');
  await sortBy(page, 'id');
  await expect(main(page)).toHaveText(['B']);
  await expect(header(page, 'id')).toHaveAttribute('aria-sort', 'ascending');
});

test('empty places among the rows of a server page are passed over', async ({ page }) => {
  await open(page);
  await page.evaluate(() => {
    const table = document.createElement('data-table') as any;
    table.columns = [{ field: 'id', header: 'Id' }];
    table.loadRows = async () => ({ rows: [null, { id: 'A' }, 'B'], total: 3 });
    document.body.append(table);
  });
  await expect(main(page)).toHaveText(['A']);
  await expect(page.getByTestId('table-loading')).toHaveCount(0);
});
