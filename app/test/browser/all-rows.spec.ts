import { expect, test, type Page } from '@playwright/test';
import { jump, showAll } from './long-page.ts';

/** The numbers of the orders at the top, middle and bottom of what is visible under the headings. 0 is blank space. */
const inView = (page: Page) =>
  page.getByRole('region', { name: 'Rows' }).evaluate((area) => {
    const box = area.getBoundingClientRect();
    const top = area.querySelector('th')!.getBoundingClientRect().bottom;
    return [top + 5, (top + box.bottom) / 2, box.bottom - 5].map((y) => {
      const row = (area.getRootNode() as ShadowRoot).elementFromPoint(box.left + 30, y)?.closest('[data-testid=row]');
      return Number(row?.getAttribute('data-row-id')?.slice(4) ?? 0);
    });
  });

const near = (from: number, to: number) => async (page: Page) => {
  await expect(async () => {
    for (const number of await inView(page)) {
      expect(number).toBeGreaterThanOrEqual(from);
      expect(number).toBeLessThanOrEqual(to);
    }
  }).toPass();
};

for (const demo of ['html', 'react', 'blazor']) {
  for (const source of ['browser', 'server']) {
    test(`all rows can be chosen and jumped around in: ${demo} demo, ${source} source`, async ({ page }) => {
      await showAll(page, `/demo/${demo}?source=${source}`);
      const rows = page.getByTestId('row');
      await expect(page.getByTestId('page-size')).toHaveValue('all');
      await expect(page.getByTestId('page-next')).toBeDisabled();
      await expect(page.getByTestId('page-last')).toBeDisabled();
      await near(1, 20)(page);
      // Only the rows near the visible area are drawn.
      expect(await rows.count()).toBeLessThan(200);

      await jump(page, 1);
      await near(9980, 10000)(page);
      await expect(rows.last()).toHaveAttribute('data-row-id', 'ORD-10000');
      await jump(page, 0.5);
      await near(4950, 5050)(page);
      await jump(page, 0.123);
      await near(1200, 1260)(page);
      await jump(page, 0);
      await near(1, 20)(page);

      // Back to pages: every row of a page is drawn.
      await page.getByTestId('page-size').selectOption('100');
      await expect(page.getByTestId('page-info')).toHaveText('1–100 of 10,000');
      await expect(rows).toHaveCount(100);
    });
  }
}

test('column widths stay put while scrolling and paging', async ({ page }) => {
  await showAll(page);
  // The widest values are far down, where they are not drawn at first.
  await page.evaluate(() => {
    document.querySelector('data-table')!.rows = Array.from({ length: 1000 }, (_, i) => ({
      id: `ORD-${String(i + 1).padStart(5, '0')}`,
      customer: i === 700 ? 'Wolfgang Amadeus Mammoth Warehousing and Forwarding Company' : 'Ada',
      country: i === 800 ? 'South Georgia and the South Sandwich Islands' : 'Chad',
      status: 'New',
      total: i === 900 ? 123_456_789_012 : 1,
    }));
  });
  await expect(page.getByTestId('page-info')).toHaveText('1–1,000 of 1,000');
  const widths = () => page.getByTestId('header').evaluateAll((all) => all.map((th) => th.getBoundingClientRect().width));
  const atTop = await widths();

  for (const share of [0.7, 0.8, 0.9, 1]) {
    await jump(page, share);
    await near(share * 1000 - 30, share * 1000 + 30)(page);
    expect(await widths()).toEqual(atTop);
  }
  await page.getByTestId('page-size').selectOption('25');
  expect(await widths()).toEqual(atTop);
  await page.getByTestId('page-last').click();
  expect(await widths()).toEqual(atTop);

  // What measures the widths is not there for tests or screen readers to find.
  await expect(page.getByTestId('row')).toHaveCount(25);
  await expect(page.getByTestId('cell')).toHaveCount(25 * 7);
  await expect(page.getByRole('row')).toHaveCount(26);
});

test('screen readers are told how many rows there are and the number of each', async ({ page }) => {
  await showAll(page);
  const table = page.getByRole('table');
  const rows = page.getByTestId('row');
  // The row of headings is counted too.
  await expect(table).toHaveAttribute('aria-rowcount', '10001');
  await expect(page.getByRole('row').first()).toHaveAttribute('aria-rowindex', '1');
  await expect(rows.first()).toHaveAttribute('aria-rowindex', '2');
  // The space standing in for rows that are not drawn is not announced as rows.
  await expect(page.getByRole('row')).toHaveCount((await rows.count()) + 1);

  await jump(page, 1);
  await near(9980, 10000)(page);
  await expect(rows.last()).toHaveAttribute('aria-rowindex', '10001');

  await page.getByTestId('page-size').selectOption('25');
  await page.getByTestId('page-next').click();
  await expect(table).toHaveAttribute('aria-rowcount', '10001');
  await expect(rows.first()).toHaveAttribute('aria-rowindex', '27');
});

test('the row holding focus stays drawn, with its neighbours', async ({ page }) => {
  await showAll(page);
  const row = (number: number) => page.locator(`[data-testid=row][data-row-id=ORD-${String(number).padStart(5, '0')}]`);
  // Stands in for a button in the row, such as the one that opens a nested table.
  await row(3).evaluate((row: HTMLElement) => {
    row.tabIndex = -1;
    row.focus();
  });

  for (const share of [0.5, 1]) {
    await jump(page, share);
    await near(share * 10_000 - 50, share * 10_000 + 50)(page);
    await expect(row(3)).toBeFocused();
    await expect(row(2)).toHaveCount(1);
    await expect(row(4)).toHaveCount(1);
    await expect(row(30)).toHaveCount(0);
  }
  await jump(page, 0);
  await near(1, 20)(page);
  await expect(row(3)).toBeFocused();
});

/** Waits for the rows to stop scrolling. Some browsers scroll smoothly after a key, and a next key would cut in. */
const still = (page: Page) =>
  page.getByRole('region', { name: 'Rows' }).evaluate(async (area) => {
    for (let last = -1; area.scrollTop !== last; await new Promise((resolve) => setTimeout(resolve, 100))) {
      last = area.scrollTop;
    }
  });

test('the arrow and page keys scroll the rows', async ({ page }) => {
  await showAll(page);
  await page.getByRole('region', { name: 'Rows' }).focus();
  const top = async () => (await inView(page))[0]!;

  const [, , bottom] = await inView(page);
  await page.keyboard.press('PageDown');
  await expect.poll(top).toBeGreaterThan(5);
  await still(page);
  // A page further on, without passing any row by.
  expect(await top()).toBeLessThanOrEqual(bottom! + 1);
  await page.keyboard.press('PageUp');
  await expect.poll(top).toBe(1);
  await page.keyboard.press('ArrowDown');
  await expect.poll(top).toBeGreaterThan(1);
  await page.keyboard.press('End');
  await near(9980, 10000)(page);
  await page.keyboard.press('Home');
  await near(1, 20)(page);
});

test('a long page that gives way to a state leaves no space behind', async ({ page }) => {
  await showAll(page);
  for (const [rows, state] of [[undefined, 'table-loading'], [[], 'table-empty']] as const) {
    await page.evaluate(() => {
      document.querySelector('data-table')!.rows = Array.from({ length: 5000 }, (_, i) => ({ id: i }));
    });
    await jump(page, 0.5);
    await page.evaluate((rows) => (document.querySelector('data-table')!.rows = rows as []), rows);
    await expect(page.getByTestId(state)).toBeInViewport();
    await expect(page.getByTestId('row')).toHaveCount(0);
  }
});
