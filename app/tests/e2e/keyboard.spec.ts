/** Everything without a mouse, and what a screen reader is told. */
import { expect, test } from '@playwright/test';
import {
  demos, expectTotal, filterButton, header, open, openButton, option, row, rows, sortButton,
} from './table.ts';

for (const demo of demos) {
  test.describe(demo, () => {
    test.beforeEach(({ page }) => open(page, demo, 'browser'));

    test('searches, sorts, filters and clears with the keyboard', async ({ page }) => {
      await page.getByTestId('search').focus();
      await page.keyboard.type('berg');
      await expect(page.getByTestId('page-info')).toContainText('of');

      await sortButton(page, 'total').focus();
      await page.keyboard.press('Enter');
      await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'ascending');
      await page.keyboard.press('Space');
      await expect(header(page, 'total')).toHaveAttribute('aria-sort', 'descending');
      await expect(sortButton(page, 'total')).toBeFocused();

      await filterButton(page, 'status').focus();
      await page.keyboard.press('Enter');
      await expect(option(page, 'New')).toBeFocused();
      await page.keyboard.press('Space');
      await expect(option(page, 'New')).toBeChecked();
      await page.keyboard.press('Escape');
      await expect(page.getByTestId('filter-panel')).toHaveCount(0);
      await expect(filterButton(page, 'status')).toBeFocused();
      await expect(filterButton(page, 'status')).toHaveAttribute('aria-expanded', 'false');

      const remove = page.getByRole('button', { name: 'Remove the filter of Status' });
      await remove.focus();
      await page.keyboard.press('Enter');
      await expect(page.getByTestId('filter-clear')).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(page.getByTestId('search')).toBeFocused();
      await expectTotal(page, 10000);
    });

    test('opens rows and pages with the keyboard, and never loses the focus', async ({ page }) => {
      await openButton(page, 'ORD-00002').focus();
      await page.keyboard.press('Enter');
      await expect(rows(page, 1)).toHaveCount(3);
      await openButton(page, 'SHP-00002-1').focus();
      await page.keyboard.press('Space');
      await expect(rows(page, 2)).toHaveCount(2);
      await expect(openButton(page, 'SHP-00002-1')).toBeFocused();

      await page.getByTestId('page-last').focus();
      await page.keyboard.press('Enter');
      // The button is disabled now, so the focus moves to one that works.
      await expect(page.getByTestId('page-previous')).toBeFocused();
      await page.getByTestId('page-first').focus();
      await page.keyboard.press('Enter');
      await expect(page.getByTestId('page-next')).toBeFocused();

      await page.getByTestId('page-size').focus();
      await page.getByTestId('page-size').selectOption('50');
      await expect(rows(page)).toHaveCount(50);
    });
  });
}

test.describe('the order of focus around a filter', () => {
  test.beforeEach(({ page }) => open(page, 'html', 'browser'));

  test('Tab leaves a filter at the control after its button, Shift+Tab at the button', async ({ page }) => {
    await filterButton(page, 'status').click();
    for (const value of ['New', 'Packed', 'Shipped', 'Delivered', 'Returned']) {
      await expect(option(page, value)).toBeFocused();
      await page.keyboard.press('Tab');
    }
    await expect(page.getByTestId('filter-panel')).toHaveCount(0);
    await expect(sortButton(page, 'ordered')).toBeFocused();

    await filterButton(page, 'customer').click();
    await expect(page.getByTestId('filter-text')).toBeFocused();
    await page.keyboard.press('Shift+Tab');
    await expect(page.getByTestId('filter-panel')).toHaveCount(0);
    await expect(filterButton(page, 'customer')).toBeFocused();
  });

  test('a date filter is filled in from the keyboard', async ({ page }) => {
    await filterButton(page, 'ordered').click();
    const from = page.getByTestId('filter-from');
    await expect(from).toBeFocused();
    await from.fill('2026-12-01');
    await page.keyboard.press('Escape');
    await expect(page.locator('.chip span')).toHaveText('Ordered: from 1 Dec 2026');
  });

  test('a click outside closes a filter, and only one is open', async ({ page }) => {
    await filterButton(page, 'customer').click();
    await filterButton(page, 'total').click();
    await expect(page.getByTestId('filter-panel')).toHaveCount(1);
    await expect(page.getByTestId('filter-from')).toBeVisible();
    await page.locator('h1').click();
    await expect(page.getByTestId('filter-panel')).toHaveCount(0);
  });

  test('the headings stay visible while the rows scroll', async ({ page }) => {
    const heading = header(page, 'customer');
    const before = (await heading.boundingBox())!.y;
    await row(page, 'ORD-00025').scrollIntoViewIfNeeded();
    await page.mouse.wheel(0, 0);
    await expect(heading).toBeInViewport();
    const box = (await page.locator('data-table .scroll').boundingBox())!;
    expect((await heading.boundingBox())!.y).toBeCloseTo(box.y, 0);
    expect(box.y).toBeLessThanOrEqual(before);
  });
});

test('a screen reader gets the names of the table and its controls, and hears of changes', async ({ page }) => {
  await open(page, 'html', 'browser');
  await expect(page.getByRole('table', { name: 'Orders' })).toBeVisible();
  await expect(page.getByRole('region', { name: 'Orders' })).toBeVisible();
  await expect(page.getByRole('columnheader', { name: 'Customer', exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Shipments of ORD-00002' })).toHaveAttribute('aria-expanded', 'false');

  const status = page.locator('data-table [role="status"]');
  await expect(status).toHaveText('Rows 1–25 of 10,000');
  await page.getByTestId('search').fill('xyz');
  await expect(status).toHaveText('Nothing found');

  await page.getByTestId('search').fill('');
  await openButton(page, 'ORD-00002').click();
  await expect(page.getByRole('table', { name: 'Shipments of ORD-00002' })).toBeVisible();
});

test('a long page tells a screen reader how many rows it has, and where each one is', async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('all');
  const table = page.getByRole('table', { name: 'Orders' });
  await expect(table).toHaveAttribute('aria-rowcount', '10001');
  await expect(rows(page).first()).toHaveAttribute('aria-rowindex', '2');
});
