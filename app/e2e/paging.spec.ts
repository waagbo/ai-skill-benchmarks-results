import { expect, test } from '@playwright/test';
import { openTable, readQuery, setProperties } from './support/page.js';

const columns = [{ field: 'n', header: 'N', type: 'number' }];
const numbers = (count: number) => Array.from({ length: count }, (_, i) => ({ n: i + 1 }));

test.beforeEach(async ({ page }) => openTable(page, { columns, rows: numbers(95) }));

test('moves between pages and says which rows are shown', async ({ page }) => {
  const info = page.getByTestId('page-info');
  const firstCell = page.getByTestId('cell').first();

  await expect(info).toHaveText('1–25 of 95');
  await expect(info).toHaveAttribute('data-total', '95');
  await expect(page.getByTestId('page-first')).toBeDisabled();
  await expect(page.getByTestId('page-previous')).toBeDisabled();

  await page.getByTestId('page-next').click();
  await expect(info).toHaveText('26–50 of 95');
  await expect(firstCell).toHaveText('26');

  await page.getByTestId('page-last').click();
  await expect(info).toHaveText('76–95 of 95');
  await page.getByTestId('page-previous').click();
  await expect(info).toHaveText('51–75 of 95');
  await page.getByTestId('page-first').click();
  await expect(firstCell).toHaveText('1');
});

test('changes the page size, showing page 1', async ({ page }) => {
  const size = page.getByTestId('page-size');
  expect(
    await size.locator('option').evaluateAll((all) => all.map((o) => (o as HTMLOptionElement).value)),
  ).toEqual(['10', '25', '50', '100', 'all']);
  await page.getByTestId('page-next').click();

  await size.selectOption('10');
  await expect(page.getByTestId('page-info')).toHaveText('1–10 of 95');
  await expect(page.getByTestId('row')).toHaveCount(10);

  await size.selectOption('all');
  await expect(page.getByTestId('page-info')).toHaveText('1–95 of 95');
  await expect(page.getByTestId('row')).toHaveCount(95);
});

test('shows page 1 after sorting', async ({ page }) => {
  await page.getByTestId('page-next').click();
  await page.getByTestId('sort-button').click();

  await expect(page.getByTestId('page-info')).toHaveText('1–25 of 95');
});

test('moves a page past the end to the last page and says so', async ({ page }) => {
  await setProperties(page, { query: { page: 99 } });

  await expect(page.getByTestId('page-info')).toHaveText('76–95 of 95');
  expect(await readQuery(page)).toMatchObject({ page: 4 });
});

test('keeps the keyboard on a usable button when the focused one is disabled', async ({ page }) => {
  await page.getByTestId('page-last').focus();
  await page.keyboard.press('Enter');
  await expect(page.getByTestId('page-previous')).toBeFocused();

  await page.getByTestId('page-first').press('Enter');
  await expect(page.getByTestId('page-next')).toBeFocused();
});

test('shows 0–0 of 0 without rows', async ({ page }) => {
  await setProperties(page, { rows: [] });

  await expect(page.getByTestId('page-info')).toHaveText('0–0 of 0');
  for (const button of ['first', 'previous', 'next', 'last']) {
    await expect(page.getByTestId(`page-${button}`)).toBeDisabled();
  }
});
