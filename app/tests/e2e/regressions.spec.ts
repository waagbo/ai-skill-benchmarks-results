// Ways of using the table that the demos do not show.
import { expect, test, type Page } from '@playwright/test';
import { open, row, watchErrors } from './helpers';

/** An empty page with the component defined, and a table made by `setup`. */
async function table(page: Page, setup: string, around = '<data-table></data-table>'): Promise<void> {
  await page.goto('/demo/html');
  await expect(page.locator('[data-testid=row]').first()).toBeVisible();
  await page.evaluate(
    ([html, script]) => {
      document.body.innerHTML = html!;
      new Function('table', script!)(document.querySelector('data-table'));
    },
    [around, setup],
  );
}

const items = `table.columns = [
  { field: 'name', header: 'Name' },
  { field: 'kind', header: 'Kind', type: 'status' },
];
table.rows = Array.from({ length: 60 }, (_, i) => ({ id: i, name: 'Item ' + i, kind: 'Kind ' + String(i % 40).padStart(2, '0') }));`;

for (const height of [20, 24, 28, 56]) {
  test(`all rows with a row height of ${height}px`, async ({ page }) => {
    const errors = watchErrors(page);
    await open(page, 'html', 'browser');
    await page.addStyleTag({ content: `data-table { --data-table-row-height: ${height}px }` });
    await page.getByTestId('page-size').selectOption('all');
    const worst = await page.locator('.scroller').evaluate(async scroller => {
      let worst = 0;
      for (let step = 0; step < 150; step++) {
        const start = performance.now();
        scroller.scrollTop += 29;
        await new Promise(resolve => requestAnimationFrame(() => setTimeout(resolve)));
        worst = Math.max(worst, performance.now() - start);
      }
      return worst;
    });
    expect(worst).toBeLessThan(200);
    await page.locator('.scroller').evaluate(scroller => (scroller.scrollTop = scroller.scrollHeight));
    await expect(row(page, 'ORD-10000')).toBeInViewport();
    expect(errors).toEqual([]);
  });
}

for (const [name, around] of [
  ['a focusable container', '<div tabindex="-1"><data-table></data-table></div>'],
  ['a modal dialog', '<dialog><data-table></data-table></dialog>'],
]) {
  test(`a filter inside ${name} works by clicking its texts`, async ({ page }) => {
    await table(page, `${items}; document.querySelector('dialog')?.showModal();`, around);
    await page.locator('[data-testid=header][data-field=kind] [data-testid=filter-button]').click();
    await page.locator('.panel-title').click();
    await page.locator('.choices label', { hasText: 'Kind 27' }).locator('span').click();
    await expect(page.getByTestId('page-info')).toHaveText('1–1 of 1');
    await expect(page.getByTestId('filter-panel')).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(page.getByTestId('filter-panel')).toHaveCount(0);
    if (name === 'a modal dialog') await expect(page.locator('dialog')).toHaveAttribute('open', '');
  });
}

test('a long list of choices stays inside the window', async ({ page }) => {
  await page.setViewportSize({ width: 900, height: 500 });
  await table(page, items);
  await page.locator('[data-testid=header][data-field=kind] [data-testid=filter-button]').click();
  const box = (await page.getByTestId('filter-panel').boundingBox())!;
  expect(box.y).toBeGreaterThanOrEqual(0);
  expect(box.y + box.height).toBeLessThanOrEqual(500);
  await page.locator('[data-testid=filter-option]').last().click();
  await expect(page.getByTestId('page-info')).toHaveText('1–1 of 1');
});

test('choices of a data source stay when the rows that had them are gone', async ({ page }) => {
  await table(
    page,
    `table.columns = [{ field: 'name', header: 'Name' }, { field: 'kind', header: 'Kind', type: 'status' }];
     const all = ['A', 'B', 'C', 'D'].map(kind => ({ id: kind, name: kind, kind }));
     table.pageSize = 2;
     table.dataSource = async ({ page, search }) => {
       const rows = all.filter(row => row.name.toLowerCase().includes(search));
       return { rows: rows.slice((page - 1) * 2, page * 2), total: rows.length };
     };`,
  );
  await page.getByTestId('page-next').click();
  await expect(page.getByTestId('page-info')).toHaveText('3–4 of 4');
  await page.getByTestId('search').fill('nothing');
  await expect(page.getByTestId('table-empty')).toBeVisible();
  await page.locator('[data-testid=header][data-field=kind] [data-testid=filter-button]').click();
  await expect(page.getByTestId('filter-option')).toHaveCount(4);
});

test('Shift+Tab never leaves the focus under the headings', async ({ page }) => {
  await open(page, 'html', 'browser');
  await page.getByTestId('page-size').selectOption('100');
  await page.getByTestId('page-next').focus();
  for (let presses = 0; presses < 40; presses++) {
    await page.keyboard.press('Shift+Tab');
    const hidden = await page.evaluate(() => {
      const root = document.querySelector('data-table')!.shadowRoot!;
      const node = root.activeElement!;
      if (node.getAttribute('data-testid') !== 'open-button') return false;
      return node.getBoundingClientRect().top < root.querySelector('thead')!.getBoundingClientRect().bottom;
    });
    expect(hidden).toBe(false);
  }
});

test('page sizes other than the usual ones are offered', async ({ page }) => {
  await table(page, items);
  for (const size of [20, 30]) {
    await page.evaluate(value => (document.querySelector('data-table')!.pageSize = value), size);
    await expect(page.getByTestId('page-size')).toHaveValue(String(size));
  }
});

test('setQuery ignores undefined, changed columns are read again, and a lost page is reported', async ({ page }) => {
  await table(page, items);
  const result = await page.evaluate(async () => {
    const table = document.querySelector('data-table')!;
    const pages: number[] = [];
    table.addEventListener('querychange', event => pages.push((event as CustomEvent).detail.page));
    const tick = () => new Promise(resolve => setTimeout(resolve));
    await tick();
    table.setQuery({ search: 'item 1', filters: undefined });
    table.setQuery({ search: undefined, page: 2 } as never);
    const search = table.query.search;

    table.setQuery({ search: '', page: 3 });
    table.rows = table.rows.slice(0, 5);
    await tick();
    await tick();

    const columns = [...table.columns];
    table.columns = columns;
    columns.push({ field: 'id', header: 'Number' });
    table.columns = columns;
    await tick();
    return { search, page: table.query.page, reported: pages.at(-1), headers: table.shadowRoot!.querySelectorAll('[data-testid=header]').length };
  });
  expect(result).toEqual({ search: 'item 1', page: 1, reported: 1, headers: 3 });
});
