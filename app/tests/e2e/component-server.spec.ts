import { expect, test, type Page } from '@playwright/test';
import { header, ids, main, open, sortBy } from './fixture.ts';
import { columns } from '../../demo/shared/columns.ts';

/**
 * A table whose pages the test answers by hand. Each request is kept in `calls`; `answer(i, total)`
 * answers request i with the rows that such a server would give for its page.
 */
async function server(page: Page) {
  await open(page);
  await page.evaluate(columns => {
    const w = window as any;
    w.calls = [];
    const table = document.createElement('data-table') as any;
    table.columns = columns;
    table.loadRows = (query: any, { signal }: { signal: AbortSignal }) =>
      new Promise((resolve, reject) => w.calls.push({ query, signal, resolve, reject }));
    document.body.append(table);
  }, columns);
  const calls = () => page.evaluate(() => (window as any).calls.map((c: any) => c.query));
  const answer = (index: number, total: number) =>
    page.evaluate(
      ([index, total]) => {
        const { query, resolve } = (window as any).calls[index!];
        const size = query.pageSize === 'all' ? total! : query.pageSize;
        const first = (query.page - 1) * size;
        const count = Math.max(0, Math.min(size, total! - first));
        resolve({ rows: Array.from({ length: count }, (_, i) => ({ id: `R${first + i + 1}`, customer: `${query.search}${first + i + 1}` })), total });
      },
      [index, total],
    );
  const fail = (index: number) => page.evaluate(i => (window as any).calls[i].reject(new Error('down')), index);
  await expect.poll(async () => (await calls()).length).toBe(1);
  return { calls, answer, fail };
}

const info = (page: Page) => page.getByTestId('page-info');

test('the first page is asked for, and loading shows until it is there', async ({ page }) => {
  const { calls, answer } = await server(page);
  expect((await calls())[0]).toEqual({ search: '', filters: {}, sort: [], page: 1, pageSize: 25 });
  await expect(page.getByTestId('table-loading')).toContainText('Loading');
  await expect(info(page)).toHaveText('');
  await expect(info(page)).not.toHaveAttribute('data-total');
  await answer(0, 60);
  await expect(page.getByTestId('table-loading')).toHaveCount(0);
  await expect(info(page)).toHaveText('1–25 of 60');
  await expect(main(page)).toHaveCount(25);
});

test('the server is told the sort order, the page and the filters', async ({ page }) => {
  const { calls, answer } = await server(page);
  await answer(0, 60);
  await sortBy(page, 'total');
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await expect(main(page)).toHaveCount(0);
  await expect(info(page)).toHaveText('1–25 of 60');
  await answer(1, 60);
  await page.getByTestId('page-next').click();
  await header(page, 'status').getByTestId('filter-button').click();
  await page.locator('[data-testid="filter-option"][data-value="New"]').click();
  await expect.poll(async () => (await calls()).at(-1)).toEqual({
    search: '',
    filters: { status: { values: ['New'] } },
    sort: [{ field: 'total', direction: 'asc' }],
    page: 1,
    pageSize: 25,
  });
  await expect(info(page)).toHaveText('');
});

test('a late answer to an earlier request does not replace a newer one', async ({ page }) => {
  const { calls, answer } = await server(page);
  await page.getByTestId('search').fill('ab');
  await expect.poll(async () => (await calls()).length).toBe(2);
  await answer(1, 1);
  await answer(0, 60);
  await expect(main(page)).toHaveCount(1);
  await expect(main(page).locator('[data-field="customer"]')).toHaveText('ab1');
  expect(await page.evaluate(() => (window as any).calls[0].signal.aborted)).toBe(true);
});

test('rows of an earlier search never show while the next one loads', async ({ page }) => {
  const { answer } = await server(page);
  await answer(0, 60);
  await page.getByTestId('search').pressSequentially('x');
  await expect(main(page)).toHaveCount(0);
  await expect(page.getByTestId('table-loading')).toBeVisible();
});

test('an error shows with Try again, which asks once more', async ({ page }) => {
  const { calls, answer, fail } = await server(page);
  await answer(0, 60);
  await page.getByTestId('page-next').click();
  await expect.poll(async () => (await calls()).length).toBe(2);
  await fail(1);
  const error = page.getByTestId('table-error');
  await expect(error).toContainText('The rows could not be loaded');
  await expect(error).toContainText('Check the connection and try again.');
  await expect(info(page)).toHaveText('26–50 of 60');
  await expect(main(page)).toHaveCount(0);
  expect(await calls()).toHaveLength(2);
  await page.getByTestId('table-retry').press('Enter');
  await expect(error).toHaveCount(0);
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await expect(page.getByRole('region', { name: 'Table rows' })).toBeFocused();
  await answer(2, 60);
  expect((await ids(page))[0]).toBe('R26');
});

test('no answer within 10 seconds is an error', async ({ page }) => {
  await page.clock.install();
  await server(page);
  await page.clock.fastForward(9_000);
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await page.clock.fastForward(1_500);
  await expect(page.getByTestId('table-error')).toBeVisible();
});

test('an open row is still open when its page comes back from the server', async ({ page }) => {
  await open(page);
  await page.evaluate(() => {
    const table = document.createElement('data-table') as any;
    table.columns = [{ field: 'id', header: 'Id' }];
    table.nested = { field: 'kids', columns: [{ field: 'id', header: 'Kid' }] };
    table.pageSize = 10;
    let requests = 0;
    (window as any).requests = () => requests;
    table.loadRows = async (query: any) => {
      requests++;
      const first = (query.page - 1) * 10;
      return { total: 20, rows: Array.from({ length: 10 }, (_, i) => ({ id: first + i, kids: [{ id: `${first + i}-a` }] })) };
    };
    document.body.append(table);
  });
  await main(page).first().getByTestId('open-button').click();
  await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveCount(1);
  expect(await page.evaluate(() => (window as any).requests())).toBe(1);
  await page.getByTestId('page-next').click();
  await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveCount(0);
  await page.getByTestId('page-previous').click();
  await expect(page.locator('[data-testid="row"][data-level="1"]')).toHaveCount(1);
});

test('a page past the end of what the server has shows the last page', async ({ page }) => {
  const { calls, answer } = await server(page);
  await answer(0, 60);
  await page.locator('data-table').evaluate((t: any) => (t.page = 99));
  await expect.poll(async () => (await calls()).at(-1).page).toBe(3);
  // A total that is not known yet: the server says it has nothing there, and the table asks again.
  await page.locator('data-table').evaluate((t: any) => {
    t.search = 'q';
    t.page = 9;
  });
  await expect.poll(async () => (await calls()).at(-1)).toMatchObject({ search: 'q', page: 9 });
  await answer((await calls()).length - 1, 30);
  await expect.poll(async () => (await calls()).at(-1)).toMatchObject({ search: 'q', page: 2 });
  await answer((await calls()).length - 1, 30);
  await expect(info(page)).toHaveText('26–30 of 30');
});

test('an application shows its own loading and error, and hears of a retry', async ({ page }) => {
  await open(page);
  await page.evaluate(columns => {
    const table = document.createElement('data-table') as any;
    table.columns = columns;
    table.loading = true;
    table.addEventListener('retry', () => {
      table.error = false;
      table.rows = [{ id: 'A' }];
    });
    document.body.append(table);
  }, columns);
  const table = page.locator('data-table');
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await expect(info(page)).toHaveText('');
  await table.evaluate((t: any) => {
    t.page = 3;
    t.loading = false;
    t.error = true;
  });
  await expect(page.getByTestId('table-loading')).toHaveCount(0);
  await expect(page.getByTestId('table-error')).toBeVisible();
  await page.getByTestId('table-retry').click();
  await expect(main(page)).toHaveCount(1);
  await expect(page.getByTestId('table-error')).toHaveCount(0);
});
