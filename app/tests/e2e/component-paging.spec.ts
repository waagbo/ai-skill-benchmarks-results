import { expect, test } from '@playwright/test';
import { ids, main, mount, sortBy } from './fixture.ts';

const button = (name: string) => `[data-testid="page-${name}"]`;

test('the buttons move to the next, previous, last and first page', async ({ page }) => {
  await mount(page);
  const info = page.getByTestId('page-info');
  await expect(info).toHaveText('1–25 of 60');
  await expect(page.locator(button('first'))).toBeDisabled();
  await expect(page.locator(button('previous'))).toBeDisabled();
  await page.locator(button('next')).click();
  await expect(info).toHaveText('26–50 of 60');
  expect((await ids(page))[0]).toBe('ORD-00026');
  await page.locator(button('last')).click();
  await expect(info).toHaveText('51–60 of 60');
  await expect(page.locator(button('next'))).toBeDisabled();
  await expect(page.locator(button('last'))).toBeDisabled();
  await page.locator(button('previous')).click();
  await expect(info).toHaveText('26–50 of 60');
  await page.locator(button('first')).click();
  await expect(info).toHaveText('1–25 of 60');
});

test('the focus stays on the paging controls when the button in use leads nowhere', async ({ page }) => {
  await mount(page);
  await page.locator(button('last')).press('Enter');
  await expect(page.locator(button('previous'))).toBeFocused();
  await page.locator(button('first')).press('Enter');
  await expect(page.locator(button('next'))).toBeFocused();
});

test('rows per page offers 10, 25, 50, 100 and all, and shows the first page', async ({ page }) => {
  await mount(page);
  const size = page.getByTestId('page-size');
  expect(await size.locator('option').evaluateAll(os => os.map(o => (o as HTMLOptionElement).value))).toEqual(['10', '25', '50', '100', 'all']);
  await expect(size).toHaveValue('25');
  await expect(size).toHaveAccessibleName('Rows per page');
  await page.locator(button('next')).click();
  await size.selectOption('10');
  await expect(page.getByTestId('page-info')).toHaveText('1–10 of 60');
  await expect(main(page)).toHaveCount(10);
  await size.selectOption('100');
  await expect(main(page)).toHaveCount(60);
  await size.selectOption('all');
  await expect(page.getByTestId('page-info')).toHaveText('1–60 of 60');
  await expect(page.locator(button('next'))).toBeDisabled();
});

test('rows scroll between headings and paging, and a new page starts at its top', async ({ page }) => {
  await mount(page, { css: 'data-table { height: 400px; }' });
  const head = page.getByTestId('header').first();
  const before = (await head.boundingBox())!.y;
  const foot = (await page.getByTestId('page-info').boundingBox())!.y;
  const scroller = page.getByRole('region', { name: 'Table rows' });
  await scroller.evaluate(s => (s.scrollTop = 500));
  expect((await head.boundingBox())!.y).toBe(before);
  expect((await page.getByTestId('page-info').boundingBox())!.y).toBe(foot);
  await page.locator(button('next')).click();
  await expect.poll(() => scroller.evaluate(s => s.scrollTop)).toBe(0);
});

test('columns keep their widths through scrolling, sorting, filtering and paging', async ({ page }) => {
  await mount(page);
  const widths = () => page.getByTestId('header').evaluateAll(hs => hs.map(h => h.getBoundingClientRect().width));
  const before = await widths();
  await sortBy(page, 'customer');
  await page.locator(button('next')).click();
  expect(await widths()).toEqual(before);
  await page.getByTestId('search').fill('xyz');
  await expect(main(page)).toHaveCount(0);
  expect(await widths()).toEqual(before);
});

test('in a narrow space the table scrolls sideways', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 700 });
  await mount(page);
  const scroller = page.getByRole('region', { name: 'Table rows' });
  expect(await scroller.evaluate(s => s.scrollWidth > s.clientWidth + 200)).toBe(true);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
  await expect(page.locator(button('next'))).toBeInViewport();
});
