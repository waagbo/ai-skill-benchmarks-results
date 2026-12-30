import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';
import { DEMOS, header, open, openFilter, row, rows } from './helpers';

const check = async (page: import('@playwright/test').Page) =>
  (await new AxeBuilder({ page }).analyze()).violations.map(violation => `${violation.id}: ${violation.nodes.map(node => node.target).join(' | ')}`);

test('the table passes axe in its different states', async ({ page }) => {
  await open(page, 'html', 'browser');
  expect(await check(page)).toEqual([]);
  await row(page, 'ORD-00002').getByTestId('open-button').click();
  await row(page, 'SHP-00002-1').getByTestId('open-button').click();
  await header(page, 'total').getByTestId('sort-button').click();
  await header(page, 'total').getByTestId('sort-button').click();
  await header(page, 'total').getByTestId('sort-button').click();
  expect(await check(page)).toEqual([]);
  for (const field of ['customer', 'status', 'ordered', 'total']) {
    await openFilter(page, field);
    expect(await check(page)).toEqual([]);
  }
  await page.keyboard.press('Escape');
  await page.getByTestId('page-size').selectOption('all');
  expect(await check(page)).toEqual([]);
  await page.getByTestId('search').fill('xyz');
  await expect(page.getByTestId('table-empty')).toBeVisible();
  expect(await check(page)).toEqual([]);
});

test('the documentation passes axe', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('#server-example [data-testid=row]').first()).toBeVisible();
  expect(await check(page)).toEqual([]);
});

for (const demo of DEMOS) {
  test(`${demo}: everything works with the keyboard`, async ({ page }) => {
    await open(page, demo, 'browser');
    const focused = () =>
      page.evaluate(() => {
        const node = document.querySelector('data-table')!.shadowRoot!.activeElement as HTMLElement | null;
        return node ? (node.dataset['testid'] ?? node.getAttribute('aria-label') ?? node.className) : null;
      });
    const tabTo = async (name: string, key = 'Tab') => {
      for (let presses = 0; presses < 60; presses++) {
        await page.keyboard.press(key);
        if ((await focused()) === name) return;
      }
      throw new Error(`Never reached ${name}`);
    };

    await tabTo('search');
    await page.keyboard.type('berg');
    await tabTo('sort-button');
    await page.keyboard.press('Enter');
    await expect(header(page, 'id')).toHaveAttribute('aria-sort', 'ascending');
    await tabTo('filter-button');
    await page.keyboard.press('Enter');
    await expect(page.getByTestId('filter-text')).toBeFocused();
    await page.keyboard.type('ORD-0');
    await page.keyboard.press('Escape');
    await expect(page.getByTestId('filter-panel')).toHaveCount(0);
    expect(await focused()).toBe('filter-button');

    // Tabbing out of a filter closes it, at either end.
    for (const field of ['status', 'ordered']) {
      await header(page, field).getByTestId('filter-button').focus();
      await page.keyboard.press('Enter');
      for (let presses = 0; presses < 12 && (await page.getByTestId('filter-panel').count()); presses++) await page.keyboard.press('Tab');
      await expect(page.getByTestId('filter-panel')).toHaveCount(0);
      expect(await focused()).toBe('filter-button');
      await page.keyboard.press('Enter');
      await page.keyboard.press('Shift+Tab');
      await expect(page.getByTestId('filter-panel')).toHaveCount(0);
    }

    await tabTo('open-button');
    await page.keyboard.press('Enter');
    await expect(rows(page, 1).first()).toBeVisible();
    await tabTo('sort-button'); // of the nested table
    await page.keyboard.press('Space');
    await expect(page.locator('[data-testid=header][data-level="1"][aria-sort]')).toHaveCount(1);

    // The last page disables the button that leads there; the focus stays on the pager.
    await page.getByTestId('page-next').focus();
    await page.keyboard.press('Tab');
    await page.keyboard.press('Enter');
    await expect(page.getByTestId('page-next')).toBeDisabled();
    expect(await focused()).toBe('page-previous');

    await page.getByRole('button', { name: /^Remove filter/ }).press('Enter');
    expect(await focused()).toBe('search');
  });
}

test('the focused row stays when it is scrolled away', async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('all');
  const button = row(page, 'ORD-00002').getByTestId('open-button');
  await button.focus();
  await page.locator('.scroller').evaluate(node => (node.scrollTop = 100_000));
  await expect(row(page, 'ORD-02501')).toBeVisible();
  await expect(button).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(rows(page, 1)).toHaveCount(3);
});

test('the headings stay visible while scrolling', async ({ page }) => {
  await open(page, 'html', 'browser');
  const before = await header(page, 'id').boundingBox();
  await page.locator('.scroller').evaluate(node => (node.scrollTop = 500));
  expect(await header(page, 'id').boundingBox()).toEqual(before);
});
