// The Server source: the table's side of loadRows, and the demo's server behind it.
import { expect, test, type Page } from '@playwright/test';
import { expectFirstPageOfOrders } from './orders.ts';

/** A table whose load function only answers when the test says so. */
async function tableWithServer(page: Page) {
  await page.goto('/');
  await page.addScriptTag({ type: 'module', url: '/data-table.js' });
  await page.evaluate(() => {
    const table = document.createElement('data-table');
    const calls: Call[] = [];
    Object.assign(window, { calls });
    table.columns = [{ field: 'name', header: 'Name' }];
    table.rows = [{ id: 'ignored', name: 'Ignored' }];
    table.loadRows = (query, signal) =>
      new Promise((resolve, reject) => calls.push({ query, signal, resolve, reject }));
    document.body.replaceChildren(table);
  });

  const calls = <T>(read: (calls: Call[]) => T) =>
    page.evaluate(`(${read})(window.calls)`) as Promise<T>;
  return {
    queries: () => calls((all) => all.map(({ query }) => query)),
    aborted: () => calls((all) => all.map(({ signal }) => signal.aborted)),
    /** Answers call number `call` with rows of these names. */
    reply: (call: number, total: number, ...names: string[]) =>
      page.evaluate(
        ([call, total, names]) => {
          const { calls } = window as unknown as { calls: Call[] };
          calls[call]!.resolve({ rows: names.map((name) => ({ id: name, name })), total });
        },
        [call, total, names] as const,
      ),
    fail: (call: number) =>
      page.evaluate((call) => (window as unknown as { calls: Call[] }).calls[call]!.reject(new Error('no')), call),
  };
}

interface Call {
  query: { search: string; filters: readonly object[]; page: number; pageSize: number | 'all' };
  signal: AbortSignal;
  resolve: (reply: { rows: object[]; total: number }) => void;
  reject: (reason: Error) => void;
}

test('loadRows gets the query, and only the reply to the latest one is shown', async ({ page }) => {
  const server = await tableWithServer(page);
  const loading = page.getByTestId('table-loading');
  const cells = page.getByTestId('cell');
  const info = page.getByTestId('page-info');
  const next = page.getByTestId('page-next');

  await expect(loading).toBeVisible();
  await expect(cells).toHaveCount(0);
  await expect(info).toHaveText('');
  await expect(info).not.toHaveAttribute('data-total');
  expect(await server.queries()).toEqual([{ search: '', filters: [], sort: [], page: 1, pageSize: 25 }]);

  await server.reply(0, 60, 'First');
  await expect(cells).toHaveText(['First']);
  await expect(loading).toHaveCount(0);
  await expect(info).toHaveText('1–25 of 60');
  await expect(info).toHaveAttribute('data-total', '60');
  await expect(page.getByRole('status')).toHaveText('Rows loaded');

  // Paging does not change how many rows match, so the position can be shown while waiting.
  await next.click();
  await expect(loading).toBeVisible();
  await expect(cells).toHaveCount(0);
  await expect(info).toHaveText('26–50 of 60');
  await expect(info).toHaveAttribute('data-total', '60');

  await next.click();
  expect(await server.queries()).toEqual([
    { search: '', filters: [], sort: [], page: 1, pageSize: 25 },
    { search: '', filters: [], sort: [], page: 2, pageSize: 25 },
    { search: '', filters: [], sort: [], page: 3, pageSize: 25 },
  ]);
  expect(await server.aborted()).toEqual([false, true, false]);
  await server.reply(2, 60, 'Third');
  await server.reply(1, 60, 'Second, too late');
  await expect(cells).toHaveText(['Third']);
  await expect(info).toHaveText('51–60 of 60');
});

test('a failed request shows the error, and Try again repeats the same query', async ({ page }) => {
  const server = await tableWithServer(page);
  const error = page.getByTestId('table-error');
  const retry = page.getByTestId('table-retry');
  const info = page.getByTestId('page-info');
  const size = page.getByTestId('page-size');

  await server.fail(0);
  await expect(error).toContainText('could not be loaded');
  await expect(page.getByRole('status')).toContainText('could not be loaded');
  await expect(page.getByTestId('table-loading')).toHaveCount(0);
  await expect(info).toHaveText('');
  await expect(info).not.toHaveAttribute('data-total');

  await retry.focus();
  await page.keyboard.press('Enter');
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await expect(error).toHaveCount(0);
  // The button is gone, and focus goes to the rows, where no key changes anything.
  await expect(page.getByRole('region', { name: 'Rows' })).toBeFocused();
  await page.keyboard.press('ArrowDown');
  await expect(size).toHaveValue('25');
  expect(await server.queries()).toHaveLength(2);
  await server.reply(1, 60, 'First');

  await page.getByTestId('page-next').click();
  await server.fail(2);
  await expect(page.getByTestId('row')).toHaveCount(0);
  await expect(info).toHaveText('26–50 of 60');
  await retry.click();
  expect((await server.queries()).slice(2)).toEqual([
    { search: '', filters: [], sort: [], page: 2, pageSize: 25 },
    { search: '', filters: [], sort: [], page: 2, pageSize: 25 },
  ]);
  await server.reply(3, 0);
  // There is one page left, the first, so the table asks for it.
  expect((await server.queries())[4]).toEqual({ search: '', filters: [], sort: [], page: 1, pageSize: 25 });
  await server.reply(4, 0);
  await expect(page.getByTestId('table-empty')).toBeVisible();
  await expect(info).toHaveText('0–0 of 0');
});

test('typing shows loading at once, asks after a pause and shows only the reply for what is typed', async ({ page }) => {
  await page.clock.install();
  const server = await tableWithServer(page);
  const search = page.getByTestId('search');
  const loading = page.getByTestId('table-loading');
  const cells = page.getByTestId('cell');
  const info = page.getByTestId('page-info');
  await server.reply(0, 60, 'First');
  await expect(cells).toHaveText(['First']);
  // From here on, time passes only when the test says so.
  await page.clock.pauseAt(Date.now() + 60_000);

  await search.pressSequentially('be');
  await expect(loading).toBeVisible();
  await expect(cells).toHaveCount(0);
  await expect(info).toHaveText('');
  await expect(info).not.toHaveAttribute('data-total');
  await page.clock.runFor(200);
  await search.pressSequentially('r');
  await page.clock.runFor(200);
  expect(await server.queries()).toHaveLength(1);

  await page.clock.runFor(100);
  expect((await server.queries()).slice(1)).toEqual([{ search: 'ber', filters: [], sort: [], page: 1, pageSize: 25 }]);

  // The next letter gives up on that request, and its reply comes too late.
  await search.pressSequentially('g');
  expect(await server.aborted()).toEqual([false, true]);
  await server.reply(1, 9, 'Too late');
  await expect(loading).toBeVisible();
  await page.clock.runFor(300);
  await server.reply(2, 7, 'Berg');
  await expect(cells).toHaveText(['Berg']);
  await expect(info).toHaveText('1–7 of 7');

  // Another choice during the pause does not wait for it to end, and asks but once.
  await search.pressSequentially('s');
  await page.getByTestId('sort-button').click();
  const last = { search: 'bergs', filters: [], sort: [{ field: 'name', direction: 'ascending' }], page: 1, pageSize: 25 };
  expect((await server.queries()).slice(3)).toEqual([last]);
  await page.clock.runFor(1000);
  expect(await server.queries()).toHaveLength(4);
});

test('typing in a text filter waits as the search does, and a Choice does not wait', async ({ page }) => {
  await page.clock.install();
  const server = await tableWithServer(page);
  await page.evaluate(() => {
    document.querySelector('data-table')!.columns = [
      { field: 'name', header: 'Name' },
      { field: 'state', header: 'State', type: 'status', choices: [{ value: 'New', label: 'Brand new' }] },
    ];
  });
  const loading = page.getByTestId('table-loading');
  const info = page.getByTestId('page-info');
  await server.reply(0, 60, 'First');
  await page.clock.pauseAt(Date.now() + 60_000);

  await page.getByTestId('header').first().getByTestId('filter-button').click();
  await page.getByTestId('filter-text').pressSequentially('be');
  await expect(loading).toBeVisible();
  await expect(info).toHaveText('');
  await page.clock.runFor(200);
  expect(await server.queries()).toHaveLength(1);
  await page.clock.runFor(100);
  const name = { field: 'name', text: 'be' };
  expect((await server.queries()).slice(1)).toEqual([{ search: '', filters: [name], sort: [], page: 1, pageSize: 25 }]);
  await server.reply(1, 9, 'Berg');
  await expect(info).toHaveText('1–9 of 9');

  await page.getByTestId('header').last().getByTestId('filter-button').click();
  await page.getByTestId('filter-option').click();
  const state = { field: 'state', values: ['New'] };
  expect((await server.queries()).slice(2)).toEqual([
    { search: '', filters: [name, state], sort: [], page: 1, pageSize: 25 },
  ]);
  await expect(page.getByRole('list', { name: 'Active filters' })).toContainText('State: Brand new');
});

test('reload asks again, and another load function alone does not', async ({ page }) => {
  const server = await tableWithServer(page);
  const info = page.getByTestId('page-info');
  await server.reply(0, 60, 'First');

  await page.evaluate(() => {
    const table = document.querySelector('data-table')!;
    const load = table.loadRows!;
    table.loadRows = (query, signal) => load(query, signal);
  });
  await expect(page.getByTestId('cell')).toHaveText(['First']);
  expect(await server.queries()).toHaveLength(1);

  await page.evaluate(() => document.querySelector('data-table')!.reload());
  // The rows may have changed, so the old total is not known to hold.
  await expect(page.getByTestId('table-loading')).toBeVisible();
  await expect(info).toHaveText('');
  await server.reply(1, 61, 'Again');
  await expect(info).toHaveText('1–25 of 61');
});

for (const demo of ['html', 'react', 'blazor']) {
  test(`the ${demo} demo gets the orders one page at a time from its server`, async ({ page }) => {
    const queries: unknown[] = [];
    let allOrders = 0;
    page.on('request', (request) => {
      if (request.url().endsWith('/api/orders/query')) queries.push(request.postDataJSON());
      if (request.url().endsWith('/api/orders')) allOrders++;
    });
    // testControls adds a count of the requests and a button that calls reload(), for this test alone.
    await page.goto(`/demo/${demo}?source=server&testControls`);
    await expectFirstPageOfOrders(page);
    await expect(page.getByText('Requests: 2')).toBeVisible();

    await page.getByRole('button', { name: 'Reload' }).click();
    await expect(page.getByText('Requests: 3')).toBeVisible();
    await expect(page.getByTestId('row').first()).toHaveAttribute('data-row-id', 'ORD-00026');
    // Showing the count renders the React and Blazor demos anew, which by itself asks for nothing.
    await page.waitForTimeout(300);
    const second = { search: '', filters: [], sort: [], page: 2, pageSize: 25 };
    expect(queries).toEqual([{ search: '', filters: [], sort: [], page: 1, pageSize: 25 }, second, second]);
    expect(allOrders).toBe(0);
  });

  test(`the ${demo} demo shows the table with the orders and nothing for the tests`, async ({ page }) => {
    await page.goto(`/demo/${demo}?source=server`);
    await expect(page.getByTestId('row')).toHaveCount(25);
    await expect(page.getByText('Requests:')).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Reload' })).toHaveCount(0);
  });

  test(`the ${demo} demo can try again after a failed fetch, with both sources`, async ({ page }) => {
    for (const [source, address] of [
      ['browser', '**/api/orders'],
      ['server', '**/api/orders/query'],
    ]) {
      await page.route(address!, (route) => route.abort(), { times: 1 });
      await page.goto(`/demo/${demo}?source=${source}`);
      await expect(page.getByTestId('table-error')).toBeVisible();
      await expect(page.getByTestId('row')).toHaveCount(0);

      await page.getByTestId('table-retry').click();
      await expect(page.getByTestId('row').first()).toHaveAttribute('data-row-id', 'ORD-00001');
      await expect(page.getByTestId('table-error')).toHaveCount(0);
    }
  });
}

test('in Blazor, a request the table gives up on is cancelled', async ({ page }) => {
  await page.goto('/demo/blazor?source=server');
  const first = page.getByTestId('row').first();
  await expect(first).toHaveAttribute('data-row-id', 'ORD-00001');
  // The second page is never answered.
  await page.route('**/api/orders/query', async (route) => {
    if (route.request().postDataJSON().page !== 2) await route.continue();
  });

  const cancelled = page.waitForEvent('requestfailed');
  await page.getByTestId('page-next').click();
  await page.getByTestId('page-next').click();

  expect((await cancelled).postDataJSON()).toEqual({ search: '', filters: [], sort: [], page: 2, pageSize: 25 });
  await expect(first).toHaveAttribute('data-row-id', 'ORD-00051');
});
