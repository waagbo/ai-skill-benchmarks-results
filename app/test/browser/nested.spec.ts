// Nested tables. The expected rows were read from data/orders.json apart from the table.
import { expect, test, type Locator, type Page } from '@playwright/test';
import { jump, showAll } from './long-page.ts';

/** A row of any level by the number of its order, shipment or item. */
const row = (page: Page, id: string) => page.locator(`[data-testid=row][data-row-id=${id}]`);
const opener = (page: Page, id: string) => row(page, id).getByTestId('open-button');
/** The ids of the rows of one Nested table, by its name, in the order shown. */
const idsIn = (table: Locator, level: number) =>
  table.locator(`[data-testid=row][data-level="${level}"] [data-testid=cell][data-field=id]`);

test('an order opens to its shipments and a shipment to its items', async ({ page }) => {
  await page.goto('/demo/html');
  await expect(row(page, 'ORD-00002')).toBeVisible();
  // Nothing below these, so nothing to open.
  await expect(opener(page, 'ORD-00001')).toHaveCount(0);
  await expect(opener(page, 'ORD-00003')).toHaveCount(0);

  const order = opener(page, 'ORD-00002');
  await expect(order).toHaveAccessibleName('Details of Order ORD-00002');
  await expect(order).toHaveAttribute('aria-expanded', 'false');
  await order.click();
  await expect(order).toHaveAttribute('aria-expanded', 'true');
  await expect(order).toBeFocused();

  const shipments = page.getByRole('table', { name: 'Order ORD-00002', exact: true });
  await expect(shipments.getByTestId('header')).toHaveText(['Shipment', 'Carrier', 'Sent', 'Weight (kg)']);
  await expect(shipments.getByTestId('header').first()).toHaveAttribute('data-level', '1');
  await expect(idsIn(shipments, 1)).toHaveText(['SHP-00002-1', 'SHP-00002-2', 'SHP-00002-3']);
  await expect(row(page, 'SHP-00002-2').getByTestId('cell')).toHaveText(['SHP-00002-2', 'PostNord', '10 Jun 2026', '12.0']);

  await opener(page, 'SHP-00002-1').click();
  const items = page.getByRole('table', { name: 'Shipment SHP-00002-1', exact: true });
  await expect(items.getByTestId('header')).toHaveText(['Item', 'Product', 'Quantity', 'Price']);
  await expect(items.getByTestId('header').first()).toHaveAttribute('data-level', '2');
  await expect(row(page, 'ITM-00002-1-2').getByTestId('cell')).toHaveText(['ITM-00002-1-2', 'Backpack', '1', '899.00']);
  await expect(row(page, 'ITM-00002-1-2')).toHaveAttribute('data-level', '2');
  // Items have nothing below them.
  await expect(items.getByTestId('open-button')).toHaveCount(0);

  // Several rows are open at once, and each closes from the keyboard too.
  await opener(page, 'ORD-00004').click();
  await expect(page.getByRole('table', { name: 'Order ORD-00004', exact: true })).toBeVisible();
  await expect(shipments).toBeVisible();
  await order.focus();
  await page.keyboard.press('Enter');
  await expect(order).toHaveAttribute('aria-expanded', 'false');
  await expect(shipments).toHaveCount(0);
  await page.keyboard.press('Space');
  await expect(order).toHaveAttribute('aria-expanded', 'true');
  await expect(shipments).toBeVisible();
});

const heading = (table: Locator, field: string) => table.locator(`[data-testid=header][data-field=${field}]`);
const button = (table: Locator, field: string) => heading(table, field).getByTestId('sort-button');

test('each Nested table sorts on its own and leaves the main table where it is', async ({ page }) => {
  await page.goto('/demo/html');
  const info = page.getByTestId('page-info');
  await page.getByTestId('page-next').click();
  await opener(page, 'ORD-00026').click();
  const shipments = page.getByRole('table', { name: 'Order ORD-00026', exact: true });
  const ids = idsIn(shipments, 1);
  await expect(ids).toHaveText(['SHP-00026-1', 'SHP-00026-2', 'SHP-00026-3']);
  await opener(page, 'SHP-00026-2').click();

  // By carrier: DHL, Posten, UPS. What is open under a row moves with it.
  await button(shipments, 'carrier').click();
  await expect(ids).toHaveText(['SHP-00026-2', 'SHP-00026-3', 'SHP-00026-1']);
  await expect(heading(shipments, 'carrier')).toHaveAttribute('aria-sort', 'ascending');
  await expect(button(shipments, 'carrier')).toHaveAccessibleName('Carrier, sorted ascending');
  await expect(button(shipments, 'carrier')).toBeFocused();
  await expect(page.getByText('Sorted by Carrier ascending in Order ORD-00026')).toBeAttached();
  await expect(shipments.getByTestId('row').nth(0)).toHaveAttribute('data-row-id', 'SHP-00026-2');
  await expect(shipments.getByRole('table', { name: 'Shipment SHP-00026-2' })).toBeVisible();
  await expect(info).toHaveText('26–50 of 10,000');
  await expect(page.locator('[data-testid=header][data-level="0"][aria-sort]')).toHaveCount(0);

  // Shift adds a column, from the keyboard too.
  await button(shipments, 'sent').focus();
  await page.keyboard.press('Shift+Enter');
  await expect(button(shipments, 'sent')).toHaveAccessibleName('Sent, sorted ascending, 2 of 2 in the sort order');
  // Without Shift it is that column alone: ascending, descending, the Original order.
  await button(shipments, 'weight').click();
  await button(shipments, 'weight').click();
  await expect(ids).toHaveText(['SHP-00026-3', 'SHP-00026-2', 'SHP-00026-1']);
  await expect(heading(shipments, 'carrier')).not.toHaveAttribute('aria-sort');
  await button(shipments, 'weight').click();
  await expect(ids).toHaveText(['SHP-00026-1', 'SHP-00026-2', 'SHP-00026-3']);
  await expect(heading(shipments, 'weight')).not.toHaveAttribute('aria-sort');
});

for (const source of ['browser', 'server']) {
  for (const demo of ['html', 'react', 'blazor']) {
    test(`open rows and their sort order survive sorting and paging: ${demo} demo, ${source} source`, async ({ page }) => {
      await page.goto(`/demo/${demo}?source=${source}`);
      await opener(page, 'ORD-00002').click();
      await opener(page, 'SHP-00002-3').click();
      const shipments = page.getByRole('table', { name: 'Order ORD-00002', exact: true });
      const items = page.getByRole('table', { name: 'Shipment SHP-00002-3', exact: true });
      await expect(shipments.locator('[data-testid=header]').filter({ hasText: 'Weight' })).toHaveText('Weight (kg)');
      await button(shipments, 'weight').click();
      await button(shipments, 'weight').click();
      // Rain jacket 1,199.00, Chef knife 649.00, Garden gloves 99.00, Notebook 49.00.
      await button(items, 'price').click();
      await button(items, 'price').click();
      const itemsByPrice = ['ITM-00002-3-3', 'ITM-00002-3-4', 'ITM-00002-3-2', 'ITM-00002-3-1'];
      await expect(idsIn(items, 2)).toHaveText(itemsByPrice);

      const orderButton = page.locator('[data-testid=header][data-level="0"][data-field=id] [data-testid=sort-button]');
      await orderButton.click();
      await orderButton.click();
      await expect(row(page, 'ORD-10000')).toBeVisible();
      await expect(row(page, 'ORD-00002')).toHaveCount(0);
      // With Order descending, the second order is next to last.
      await page.getByTestId('page-last').click();
      await expect(opener(page, 'ORD-00002')).toHaveAttribute('aria-expanded', 'true');
      await expect(idsIn(shipments, 1)).toHaveText(['SHP-00002-3', 'SHP-00002-2', 'SHP-00002-1']);
      await expect(heading(shipments, 'weight')).toHaveAttribute('aria-sort', 'descending');
      await expect(opener(page, 'SHP-00002-3')).toHaveAttribute('aria-expanded', 'true');
      await expect(idsIn(items, 2)).toHaveText(itemsByPrice);
    });
  }
}

/** The numbers of the orders in view, and whether anything but rows shows: blank space where rows should be. */
const look = (page: Page) =>
  page.getByRole('region', { name: 'Rows' }).evaluate(async (area) => {
    // Let what has come into view be drawn.
    await new Promise(requestAnimationFrame);
    await new Promise(requestAnimationFrame);
    const box = area.getBoundingClientRect();
    const top = area.querySelector('th')!.getBoundingClientRect().bottom;
    const root = area.getRootNode() as ShadowRoot;
    const blank = [top + 2, (top + box.bottom) / 2, box.bottom - 2].some((y) => {
      const line = root.elementFromPoint(box.left + 60, y)?.closest('tr');
      return !line || Boolean(line.closest('[aria-hidden=true]'));
    });
    const orders = [...area.querySelectorAll('[data-testid=row][data-level="0"]')].filter((row) => {
      const { top: from, bottom: to } = row.getBoundingClientRect();
      return to > top && from < box.bottom;
    });
    return { blank, numbers: orders.map((row) => Number(row.getAttribute('data-row-id')!.slice(4))) };
  });

const topOf = (locator: Locator) => locator.evaluate((element) => element.getBoundingClientRect().top);

for (const source of ['browser', 'server']) {
  test(`with all rows on one page, rows of very different heights scroll as they should: ${source} source`, async ({ page }) => {
    // Tall enough for the table's full height, so that ORD-00005, far under the second order, is drawn at the top.
    await page.setViewportSize({ width: 1280, height: 900 });
    await showAll(page, `/demo/html?source=${source}`);
    const headers = page.locator('[data-testid=header][data-level="0"]');
    const widths = () => headers.evaluateAll((all) => all.map((th) => th.getBoundingClientRect().width));
    const before = await widths();
    // The second order becomes far taller than the visible area.
    for (const id of ['ORD-00002', 'SHP-00002-1', 'SHP-00002-2', 'SHP-00002-3', 'ORD-00005']) await opener(page, id).click();
    expect(await widths()).toEqual(before);
    // Without focus in it, the row is not kept drawn once out of sight.
    await page.getByTestId('page-info').click();

    await jump(page, 0.5);
    await expect(row(page, 'ORD-00002')).toHaveCount(0);
    const middle = await look(page);
    expect(middle.blank).toBe(false);
    expect(Math.abs(middle.numbers[0]! - 5000)).toBeLessThan(100);

    // Down from the top in steps: no blank space, and no order passed by.
    await jump(page, 0);
    const seen = new Set<number>();
    for (let step = 0; step < 14; step++) {
      const view = await look(page);
      expect(view.blank).toBe(false);
      view.numbers.forEach((number) => seen.add(number));
      await page.getByRole('region', { name: 'Rows' }).evaluate((area) => area.scrollBy(0, 200));
    }
    expect([...seen]).toEqual(Array.from({ length: seen.size }, (_, i) => i + 1));
    expect(seen.size).toBeGreaterThan(8);
    await jump(page, 0);
    await expect(opener(page, 'ORD-00005')).toHaveAttribute('aria-expanded', 'true');
    await expect(opener(page, 'SHP-00002-3')).toHaveAttribute('aria-expanded', 'true');

    // Opening and sorting far down leaves the row where it is.
    await jump(page, 0.7);
    await expect.poll(async () => (await look(page)).blank).toBe(false);
    // The third order in view that has shipments.
    const id = await page.getByRole('region', { name: 'Rows' }).evaluate((area) => {
      const from = area.getBoundingClientRect().top + 80;
      const buttons = [...area.querySelectorAll('[data-testid=open-button]')];
      return buttons.filter((button) => button.getBoundingClientRect().top > from)[2]!.closest('tr')!.dataset.rowId!;
    });
    const button = opener(page, id);
    const at = await topOf(button);
    await button.click();
    await expect(button).toHaveAttribute('aria-expanded', 'true');
    await expect.poll(async () => (await look(page)).blank).toBe(false);
    expect(Math.abs((await topOf(button)) - at)).toBeLessThan(2);
    const sort = page.locator('[data-testid=header][data-level="1"][data-field=weight] [data-testid=sort-button]').last();
    const sortAt = await topOf(sort);
    await sort.click();
    await expect(sort).toBeFocused();
    expect(Math.abs((await topOf(sort)) - sortAt)).toBeLessThan(2);
    expect(await widths()).toEqual(before);

    await jump(page, 1);
    await expect.poll(async () => (await look(page)).numbers.at(-1)).toBe(10_000);
    expect((await look(page)).blank).toBe(false);
  });
}

test('rows written again by the application keep what is open and the focus', async ({ page }) => {
  await page.goto('/demo/html');
  await opener(page, 'ORD-00002').click();
  await opener(page, 'SHP-00002-1').click();
  const shipments = page.getByRole('table', { name: 'Order ORD-00002', exact: true });
  const product = button(page.getByRole('table', { name: 'Shipment SHP-00002-1', exact: true }), 'product');
  // Backpack, then Board game.
  await product.click();

  for (const focused of [product, button(shipments, 'sent'), opener(page, 'SHP-00002-1')]) {
    await focused.focus();
    await page.evaluate(() => {
      const table = document.querySelector('data-table')!;
      table.columns = [...table.columns];
      table.nested = { ...table.nested! };
      table.rows = structuredClone(table.rows);
    });
    await expect(focused).toBeFocused();
    await page.evaluate(() => (document.querySelector('data-table')!.locale = 'nb-NO'));
    await expect(focused).toBeFocused();
    await page.evaluate(() => (document.querySelector('data-table')!.locale = undefined));
  }
  await expect(idsIn(page.getByRole('table', { name: 'Shipment SHP-00002-1', exact: true }), 2)).toHaveText([
    'ITM-00002-1-2',
    'ITM-00002-1-1',
  ]);
});
