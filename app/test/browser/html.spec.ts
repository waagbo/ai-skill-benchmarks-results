import { expect, test } from '@playwright/test';
import { expectFirstPageOfOrders } from './orders.ts';

test('the plain HTML demo shows the first 25 orders', async ({ page }) => {
  for (const address of ['/demo/html', '/demo/html?source=browser']) {
    await page.goto(address);
    await expectFirstPageOfOrders(page);
  }
});

test('the basic use works, with its loading and empty states', async ({ page }) => {
  await page.goto('/');
  await page.addScriptTag({ type: 'module', url: '/data-table.js' });
  await page.evaluate(() => {
    document.body.replaceChildren(document.createElement('data-table'));
  });
  const loading = page.getByTestId('table-loading');
  const empty = page.getByTestId('table-empty');
  await expect(loading).toHaveText('Loading');

  // A second copy of the module on the same page.
  await page.evaluate(async () => {
    const copy = '/data-table.js?copy';
    await import(copy);
  });

  await page.evaluate(() => {
    const table = document.querySelector('data-table')!;
    table.columns = [
      { field: 'name', header: 'Name' },
      { field: 'price', header: 'Price', type: 'number' },
    ];
    table.rows = [];
  });
  await expect(empty).toContainText('Nothing found');
  await expect(loading).toHaveCount(0);

  await page.evaluate(() => {
    const table = document.querySelector('data-table')!;
    table.rows = [
      { name: 'Desk lamp', price: 349 },
      { name: 'Notebook', price: 49 },
    ];
  });
  await expect(page.getByTestId('cell')).toHaveText(['Desk lamp', '349', 'Notebook', '49']);
  await expect(empty).toHaveCount(0);
});

test('the user pages through the orders and chooses how many to see', async ({ page }) => {
  await page.goto('/demo/html');
  const info = page.getByTestId('page-info');
  const first = page.getByTestId('page-first');
  const previous = page.getByTestId('page-previous');
  const next = page.getByTestId('page-next');
  const last = page.getByTestId('page-last');
  const size = page.getByTestId('page-size');
  const rows = page.getByTestId('row');
  const shows = async (text: string, from: string, to: string) => {
    await expect(info).toHaveText(text);
    await expect(rows.first()).toHaveAttribute('data-row-id', from);
    await expect(rows.last()).toHaveAttribute('data-row-id', to);
  };

  await shows('1–25 of 10,000', 'ORD-00001', 'ORD-00025');
  await expect(info).toHaveAttribute('data-total', '10000');
  await expect(info).toHaveAttribute('aria-live', 'polite');
  await expect(first).toBeDisabled();
  await expect(previous).toBeDisabled();

  await next.click();
  await shows('26–50 of 10,000', 'ORD-00026', 'ORD-00050');
  await last.click();
  await shows('9,976–10,000 of 10,000', 'ORD-09976', 'ORD-10000');
  await expect(next).toBeDisabled();
  await expect(last).toBeDisabled();
  await previous.click();
  await shows('9,951–9,975 of 10,000', 'ORD-09951', 'ORD-09975');
  await first.click();
  await shows('1–25 of 10,000', 'ORD-00001', 'ORD-00025');

  await expect(size).toHaveValue('25');
  await expect(size.locator('option')).toHaveText(['10', '25', '50', '100', 'All']);
  await next.click();
  await size.selectOption('100');
  await shows('1–100 of 10,000', 'ORD-00001', 'ORD-00100');
  await expect(rows).toHaveCount(100);
});

test('paging works from the keyboard and focus stays on a button that leads somewhere', async ({ page }) => {
  await page.goto('/demo/html');
  const button = (name: string) => page.getByRole('button', { name: `${name} page` });
  const size = page.getByRole('combobox', { name: 'Rows per page' });
  const info = page.getByTestId('page-info');
  await expect(info).toHaveText('1–25 of 10,000');

  await size.focus();
  await page.keyboard.press('Tab');
  await expect(button('Next')).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(info).toHaveText('26–50 of 10,000');
  await expect(button('Next')).toBeFocused();

  await page.keyboard.press('Tab');
  await page.keyboard.press('Space');
  await expect(info).toHaveText('9,976–10,000 of 10,000');
  await expect(button('Previous')).toBeFocused();

  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Enter');
  await expect(info).toHaveText('1–25 of 10,000');
  await expect(button('Next')).toBeFocused();
});

test('new rows and columns keep the current page, or go to the last one that exists', async ({ page }) => {
  await page.goto('/demo/html');
  const info = page.getByTestId('page-info');
  const next = page.getByTestId('page-next');
  const give = (count: number | undefined) =>
    page.evaluate((count) => {
      const rows = count === undefined ? undefined : Array.from({ length: count }, (_, i) => ({ id: i + 1 }));
      document.querySelector('data-table')!.rows = rows;
    }, count);
  await expect(info).toHaveText('1–25 of 10,000');
  await next.click();
  await next.click();

  await give(200);
  await expect(info).toHaveText('51–75 of 200');
  await give(40);
  await expect(info).toHaveText('26–40 of 40');

  // An application may write its columns anew at any time.
  await page.evaluate(() => {
    const table = document.querySelector('data-table')!;
    table.columns = table.columns.map((column) => ({ ...column }));
  });
  await expect(info).toHaveText('26–40 of 40');

  await give(undefined);
  await expect(info).toHaveText('');
  await expect(info).not.toHaveAttribute('data-total');
  await expect(next).toBeDisabled();
  await give(40);
  await expect(info).toHaveText('26–40 of 40');

  // Every button now leads nowhere, so focus moves to the page size.
  await page.getByTestId('page-previous').focus();
  await give(10);
  await expect(info).toHaveText('1–10 of 10');
  await expect(page.getByTestId('page-size')).toBeFocused();

  await give(0);
  await expect(info).toHaveText('0–0 of 0');
  await expect(info).toHaveAttribute('data-total', '0');
});
