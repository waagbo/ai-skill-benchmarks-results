// All rows on one page, with some of them open.
import { expect, test } from '@playwright/test';
import { column, open, row, rows, sortButton } from './helpers.ts';

test.beforeEach(async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('all');
});

const viewport = (page: import('@playwright/test').Page) => page.locator('data-table .viewport');

test('keeps rows and their sort order open while they are scrolled away', async ({ page }) => {
  await row(page, 'ORD-00002').getByTestId('open-button').click();
  await row(page, 'SHP-00002-1').getByTestId('open-button').click();
  await sortButton(page, 'weight', 1).click();
  await sortButton(page, 'weight', 1).click();
  await viewport(page).evaluate((element) => (element.scrollTop = 200_000));
  await expect(row(page, 'ORD-00002')).toHaveCount(0);
  await viewport(page).evaluate((element) => (element.scrollTop = 0));
  await expect(rows(page, 2)).toHaveCount(2);
  expect(await column(page, 'weight', 1)).toEqual(['12.9', '12.0', '5.9']);
});

test('keeps the last row at the end, and tells rows their place', async ({ page }) => {
  const table = page.getByRole('table', { name: 'Orders' });
  await expect(table).toHaveAttribute('aria-rowcount', '10001');
  await row(page, 'ORD-00002').getByTestId('open-button').click();
  await row(page, 'ORD-00004').getByTestId('open-button').click();
  await expect(table).toHaveAttribute('aria-rowcount', '10003');
  await expect(row(page, 'ORD-00003')).toHaveAttribute('aria-rowindex', '5');

  await viewport(page).evaluate((element) => (element.scrollTop = element.scrollHeight));
  await expect(row(page, 'ORD-10000')).toBeInViewport();
  await expect(row(page, 'ORD-10000')).toHaveAttribute('aria-rowindex', '10003');
  // No empty space below the last row.
  const last = await row(page, 'ORD-10000').boundingBox();
  const box = await viewport(page).boundingBox();
  expect(box!.y + box!.height - (last!.y + last!.height)).toBeLessThan(4);
});

test('never leaves a gap while scrolling through open rows', async ({ page }) => {
  for (const id of ['ORD-00002', 'ORD-00004', 'ORD-00005', 'ORD-00006']) await row(page, id).getByTestId('open-button').click();
  const gaps = await viewport(page).evaluate(async (element) => {
    const root = element.getRootNode() as ShadowRoot;
    const box = element.getBoundingClientRect();
    let found = 0;
    for (let top = 0; top < 4000; top += 170) {
      element.scrollTop = top;
      await new Promise((resolve) => requestAnimationFrame(() => setTimeout(resolve)));
      for (let y = box.y + 50; y < box.bottom - 5; y += 30) {
        const hit = root.elementFromPoint(box.x + 200, y);
        if (!hit?.closest('tr.row, tr.detail')) found++;
      }
    }
    return found;
  });
  expect(gaps).toBe(0);
});

test('does not drop the focus when the focused row is scrolled away', async ({ page }) => {
  await row(page, 'ORD-00002').getByTestId('open-button').focus();
  await viewport(page).evaluate((element) => (element.scrollTop = 200_000));
  await expect(row(page, 'ORD-00002')).toHaveCount(0);
  await expect(viewport(page)).toBeFocused();
});

test('scrolls to where it is told while a row has the focus', async ({ page }) => {
  const button = row(page, 'ORD-00004').getByTestId('open-button');
  await row(page, 'ORD-00002').getByTestId('open-button').click();
  await button.click();
  const [target, actual] = await viewport(page).evaluate(async (element) => {
    element.scrollTop = element.scrollHeight;
    const set = element.scrollTop;
    await new Promise((resolve) => requestAnimationFrame(() => setTimeout(resolve)));
    return [set, element.scrollTop];
  });
  expect(actual).toBe(target);
});

for (const height of ['16px', '24px', '33.3px', '56px']) {
  test(`scrolls with rows of ${height}`, async ({ page }) => {
    await page.locator('data-table').evaluate((table, h) => table.style.setProperty('--data-table-row-height', h), height);
    await page.getByTestId('page-size').selectOption('10');
    await page.getByTestId('page-size').selectOption('all');
    for (const top of [1746, 90_000, 1_000_000]) {
      await viewport(page).evaluate((element, y) => (element.scrollTop = y), top);
      await expect(rows(page).first()).toBeAttached();
    }
    await expect(row(page, 'ORD-10000')).toBeInViewport();
    // A row with a button to open it is as high as one without.
    const heights = await rows(page).evaluateAll((all) => [...new Set(all.map((r) => Math.round(r.getBoundingClientRect().height)))]);
    expect(heights).toHaveLength(1);
  });
}

test('the Tab key gets past a long run of rows with nothing to open', async ({ page }) => {
  await sortButton(page, 'status').click();
  const orders = (await (await page.request.get('/data/orders.json')).json()) as { id: string; status: string }[];
  // Delivered is first by its name; after it come New and Packed, which have no shipments.
  const delivered = orders.filter((order) => order.status === 'Delivered');
  const last = delivered.at(-1)!.id;
  const following = orders.find((order) => order.status === 'Returned')!.id;
  await viewport(page).evaluate((element, index) => (element.scrollTop = index * 40 - 200), delivered.length - 1);
  await row(page, last).getByTestId('open-button').focus();
  await page.keyboard.press('Tab');
  await expect(row(page, following).getByTestId('open-button')).toBeFocused();
  await expect(row(page, following)).toBeInViewport();
  await page.keyboard.press('Shift+Tab');
  await expect(row(page, last).getByTestId('open-button')).toBeFocused();
});
