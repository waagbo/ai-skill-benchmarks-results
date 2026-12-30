import { expect, test } from '@playwright/test';
import { openTable, setProperties } from './support/page.js';

const columns = [
  { field: 'code', header: 'Code' },
  { field: 'amount', header: 'Amount', type: 'number', decimals: 2 },
  { field: 'day', header: 'Day', type: 'date' },
  {
    field: 'state',
    header: 'State',
    type: 'status',
    choices: [{ value: 'on', label: 'On', color: '#1f9d61' }],
  },
];
const rows = [
  { code: 'A', amount: 19974, day: '2026-09-03', state: 'on' },
  { code: 'B', amount: null, day: null, state: null },
];

test('formats cells by the type of their column', async ({ page }) => {
  await openTable(page, { columns, rows });

  await expect(page.getByTestId('cell')).toHaveText([
    'A',
    '19,974.00',
    '3 Sep 2026',
    'On',
    'B',
    '–',
    '–',
    '–',
  ]);
  await expect(page.locator('.dot')).toHaveCount(1);
  await expect(page.locator('.dot')).toHaveAttribute('aria-hidden', 'true');
  await expect(page.getByTestId('cell').nth(1)).toHaveCSS('text-align', 'right');
});

test('follows the locale, the label and the row key', async ({ page }) => {
  await openTable(page, { columns, rows, locale: 'de-DE', label: 'Codes', rowKey: 'code' });

  await expect(page.getByTestId('cell').nth(1)).toHaveText('19.974,00');
  await expect(page.getByRole('table', { name: 'Codes' })).toBeVisible();
  await expect(page.getByTestId('row').nth(1)).toHaveAttribute('data-row-id', 'B');
});

test('keeps rows at a fixed height and shows cut text in a tooltip', async ({ page }) => {
  const long = 'A very long text '.repeat(20).trim();
  await openTable(page, { columns, rows: [{ code: 'short' }] });
  await setProperties(page, { rows: [{ code: long }, { code: 'short' }] });
  const cell = page.locator('[data-testid="cell"][data-field="code"]');

  await cell.first().hover();
  await expect(cell.first()).toHaveAttribute('title', long);
  await cell.nth(1).hover();
  await expect(cell.nth(1)).not.toHaveAttribute('title');
  const heights = await page.getByTestId('row').evaluateAll((all) => all.map((row) => row.clientHeight));
  expect(new Set(heights).size).toBe(1);
});
