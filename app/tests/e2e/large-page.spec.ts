/** All 10,000 rows on one page: only the rows near the visible area are in the document. */
import { expect, test, type Page } from '@playwright/test';
import { expectRows, open, openButton, row, rows, sortButton, sources } from './table.ts';

const scrollTo = (page: Page, fraction: number) =>
  page.locator('data-table .scroll').evaluate((scroller, at) => {
    scroller.scrollTop = (scroller.scrollHeight - scroller.clientHeight) * at;
  }, fraction);

const widths = (page: Page) =>
  page.getByTestId('header').evaluateAll((all) => all.map((one) => Math.round(one.getBoundingClientRect().width)));

for (const source of sources) {
  test(`${source}: shows every row on the way down`, async ({ page }) => {
    await open(page, 'html', source);
    await page.getByTestId('page-size').selectOption('all');
    await expect(page.getByTestId('page-info')).toHaveText('1–10,000 of 10,000');
    await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-00001');
    expect(await rows(page).count()).toBeLessThan(100);
    const before = await widths(page);

    await scrollTo(page, 0.5);
    await expect(row(page, 'ORD-05000')).toBeInViewport();
    // From the middle straight to the end: every row that was drawn is replaced.
    await scrollTo(page, 1);
    await expect(row(page, 'ORD-10000')).toBeInViewport();
    expect(await widths(page)).toEqual(before);
    await scrollTo(page, 0);
    await expect(row(page, 'ORD-00001')).toBeInViewport();
  });
}

test('an open row keeps its place and height when it scrolls away and back', async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('all');
  await openButton(page, 'ORD-00002').click();
  await openButton(page, 'SHP-00002-1').click();
  const height = () =>
    page.locator('data-table .scroll').evaluate((scroller) => scroller.scrollHeight);
  const open2 = await height();

  await scrollTo(page, 0.7);
  await expect(row(page, 'ORD-00002')).toHaveCount(0);
  await scrollTo(page, 0);
  await expect(rows(page, 1)).toHaveCount(3);
  await expect(rows(page, 2)).toHaveCount(2);
  expect(await height()).toBe(open2);

  await scrollTo(page, 1);
  await expect(row(page, 'ORD-10000')).toBeInViewport();

  await scrollTo(page, 0);
  await openButton(page, 'ORD-00002').click();
  await expect.poll(height).toBeLessThan(open2);
});

test('sorting a long page starts at the top again', async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('all');
  await scrollTo(page, 0.5);
  await sortButton(page, 'id').click();
  await sortButton(page, 'id').click();
  await expect(rows(page).first()).toHaveAttribute('data-row-id', 'ORD-10000');
  await expect(rows(page).first()).toBeInViewport();
});

test('Tab goes from one row to the next, far down the list', async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('all');
  await openButton(page, 'ORD-00002').focus();
  // Without a pause between the keys, which is faster than the scroll events.
  for (let press = 0; press < 120; press++) await page.keyboard.press('Tab');
  const focused = page.locator('[data-testid="open-button"]:focus');
  await expect(focused).toBeVisible();
  const id = await focused.evaluate((button) => button.closest('tr')!.dataset['rowId']!);
  expect(Number(id.slice(4))).toBeGreaterThan(150);
  await expectRows(page, await rows(page).evaluateAll((all) => all.map((one) => one.getAttribute('data-row-id')!)));
});
