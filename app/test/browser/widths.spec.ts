// Column widths stay put, whatever rows come: with a Server source, which sends only a page of them, and where
// scrollbars take up room.
import { expect, test, type Page } from '@playwright/test';

// Headless Chromium hides scrollbars, which take up width in the browsers people have.
test.use({ launchOptions: { ignoreDefaultArgs: ['--hide-scrollbars'] } });

const widths = (page: Page) =>
  page.getByTestId('header').evaluateAll((all) => all.map((th) => th.getBoundingClientRect().width));

/** Whether all of every cell's text lies inside the cell. */
const allInside = (page: Page) =>
  page.getByTestId('cell').evaluateAll((cells) =>
    cells.every((cell) => {
      const box = cell.getBoundingClientRect();
      const range = document.createRange();
      range.selectNodeContents(cell);
      return [...range.getClientRects()].every((text) => text.left >= box.left - 1 && text.right <= box.right + 1);
    }),
  );

test('a Server source that sends wider values later does not widen a column', async ({ page }) => {
  await page.goto('/');
  await page.addScriptTag({ type: 'module', url: '/data-table.js' });
  await page.evaluate(() => {
    const table = document.createElement('data-table');
    table.columns = [
      { field: 'name', header: 'Name' },
      { field: 'state', header: 'State', type: 'status', choices: [{ value: 'a', label: 'New' }, { value: 'b', label: 'Waiting for the carrier' }] },
      { field: 'sent', header: 'Sent', type: 'date' },
      { field: 'sum', header: 'Sum', type: 'number', decimals: 2 },
    ];
    const first = { id: 1, name: 'Ann', state: 'a', sent: '2026-07-01', sum: 900 };
    const later = {
      id: 2,
      name: 'Bartholomew Featherstonehaugh-Worthington, Daughters, Sons and Grandchildren of Upper Bumblethorpe',
      state: 'b',
      sent: '2026-05-28',
      sum: 8888,
    };
    table.loadRows = async ({ page, sort }) => ({ rows: [page === 1 && !sort.length ? first : later], total: 50 });
    document.body.replaceChildren(table);
  });
  const name = page.locator('[data-testid=cell][data-field=name]');
  await expect(name).toHaveText('Ann');
  const asLoaded = await widths(page);
  const height = (await name.boundingBox())!.height;

  await page.getByTestId('page-next').click();
  await expect(name).toHaveText(/^Bartholomew/);
  expect(await widths(page)).toEqual(asLoaded);
  // The longer text takes more lines instead, and all of it can be read.
  expect((await name.boundingBox())!.height).toBeGreaterThan(height);
  expect(await allInside(page)).toBe(true);
  // What the columns say their values can be is made room for from the start, so it stays on one line.
  for (const field of ['state', 'sent', 'sum']) {
    const lines = await page.locator(`[data-testid=cell][data-field=${field}]`).evaluate((cell) => {
      const range = document.createRange();
      range.selectNodeContents(cell);
      return new Set([...range.getClientRects()].map((text) => Math.round(text.bottom))).size;
    });
    expect(lines, field).toBe(1);
  }

  await page.getByRole('button', { name: 'Name', exact: true }).click();
  await expect(name).toHaveText(/^Bartholomew/);
  expect(await widths(page)).toEqual(asLoaded);
});

for (const source of ['browser', 'server']) {
  test(`column widths stay put when the rows no longer fill the height: ${source} source`, async ({ page }) => {
    await page.goto(`/demo/html?source=${source}`);
    const rows = page.getByTestId('row');
    await expect(rows).toHaveCount(25);
    const asLoaded = await widths(page);

    await page.getByTestId('search').fill('ORD-00002');

    await expect(rows).toHaveCount(1);
    expect(await widths(page)).toEqual(asLoaded);
  });
}

test('reload() makes room for what has changed in the rows, so that sorting then moves no column', async ({ page }) => {
  await page.goto('/');
  await page.addScriptTag({ type: 'module', url: '/data-table.js' });
  await page.evaluate(() => {
    const rows = Array.from({ length: 30 }, (_, id) => ({ id, name: `Name ${id}`, place: 'Oslo' }));
    const table = document.createElement('data-table');
    table.columns = [
      { field: 'name', header: 'Name' },
      { field: 'place', header: 'Place' },
    ];
    table.rows = rows;
    document.body.replaceChildren(table);
    Object.assign(window, { rows });
  });
  await expect(page.getByTestId('row')).toHaveCount(25);

  // Changed in place, in a row of the second page.
  await page.evaluate(() => {
    (window as unknown as { rows: { name: string }[] }).rows[29]!.name = 'Bartholomew Featherstonehaugh-Worthington';
    document.querySelector('data-table')!.reload();
  });
  const afterReload = await widths(page);
  await page.getByTestId('page-next').click();
  await expect(page.getByTestId('cell').filter({ hasText: 'Bartholomew' })).toBeVisible();

  expect(await widths(page)).toEqual(afterReload);
});
