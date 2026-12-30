import { expect, test, type Page } from '@playwright/test';
import { buildSync } from 'esbuild';
import { fileURLToPath } from 'node:url';
import { columns, nested } from '../site/shared/orders.js';
import type { Filter, SortEntry, TableQuery } from '../packages/table/src/types.js';

const COLUMNS = ['id', 'customer', 'country', 'status', 'ordered', 'delivered', 'total'];

const by = (field: string, direction: SortEntry['direction'] = 'ascending'): SortEntry => ({
  field,
  direction,
});
const text = (field: string, value: string): Filter => ({ field, type: 'text', text: value });
const choices = (...values: string[]): Filter => ({ field: 'status', type: 'choices', values });
const range = (field: string, from: number | string | null, to: number | string | null): Filter => ({
  field,
  type: 'range',
  from,
  to,
});
const query = (part: Partial<TableQuery>): TableQuery => ({
  search: '',
  filters: [],
  sort: [],
  page: 1,
  pageSize: 'all',
  ...part,
});

const queries: TableQuery[] = [
  query({}),
  ...COLUMNS.flatMap((field) => [query({ sort: [by(field)] }), query({ sort: [by(field, 'descending')] })]),
  query({ sort: [by('country'), by('status'), by('total', 'descending')] }),
  query({ sort: [by('status', 'descending'), by('delivered'), by('customer', 'descending')] }),
  query({ sort: [by('delivered', 'descending'), by('customer')] }),
  // Searches that match the orders, their shipments and their items.
  ...[
    'berg',
    '  BERG ',
    'de vries',
    'ö',
    'å',
    'ostberg',
    '<b>',
    'ord-0000',
    'shp-0999',
    'shp-00002-1',
    'itm-00002-1-2',
    'postnord',
    'lamp',
    'no such thing',
  ].map((search) => query({ search, sort: [by('customer')] })),
  query({ filters: [text('customer', 'ØLLER')] }),
  query({ filters: [text('country', 'land'), text('id', '00')] }),
  query({ filters: [choices('New')] }),
  query({ filters: [choices('Returned', 'Packed')], sort: [by('total')] }),
  query({ filters: [range('total', 1000, 1000)] }),
  query({ filters: [range('total', null, 499.5)] }),
  query({ filters: [range('total', 100000, null)] }),
  query({ filters: [range('total', 500, 100)] }),
  query({ filters: [range('ordered', '2026-03-01', '2026-03-31')] }),
  query({ filters: [range('delivered', null, '2026-01-20')] }),
  query({ filters: [range('delivered', '2026-12-01', null)] }),
  query({
    search: 'berg',
    filters: [choices('Shipped', 'Delivered'), range('total', 5000, 20000)],
    sort: [by('total', 'descending')],
  }),
  query({ search: 'bike', filters: [text('country', 'nor')], sort: [by('ordered'), by('id', 'descending')] }),
];

/** The model the component uses in the browser, made to run in the page. */
const model = buildSync({
  entryPoints: [fileURLToPath(new URL('../packages/table/src/model/local-source.ts', import.meta.url))],
  bundle: true,
  write: false,
  format: 'iife',
  globalName: 'model',
}).outputFiles[0]?.text as string;

async function idsFromServer(page: Page, asked: TableQuery): Promise<string[]> {
  const response = await page.request.post('/api/orders/query', { data: asked });
  expect(response.ok()).toBe(true);
  const { rows, total } = (await response.json()) as { rows: { id: string }[]; total: number };
  expect(total).toBe(rows.length);
  return rows.map((row) => row.id);
}

test('browser and server give the same orders in the same order', async ({ page }) => {
  test.setTimeout(120_000);
  await page.goto('/demo/html?source=server');
  await page.addScriptTag({ content: model });
  await page.evaluate(
    async ([columns, nested]) => {
      const rows = (await (await fetch('/orders.json')).json()) as object[];
      const { createLocalSource } = (
        window as never as { model: typeof import('../packages/table/src/model/local-source.js') }
      ).model;
      (window as never as { local: unknown }).local = createLocalSource(
        rows,
        columns as never,
        nested as never,
      );
    },
    [columns, nested] as const,
  );

  const different: string[] = [];
  let nonEmpty = 0;
  for (const asked of queries) {
    const browser = await page.evaluate(
      (asked) =>
        (window as never as { local: (query: unknown) => { rows: { id: string }[] } })
          .local(asked)
          .rows.map((row) => row.id),
      asked,
    );
    const server = await idsFromServer(page, asked);
    if (browser.join() !== server.join()) different.push(JSON.stringify(asked));
    if (server.length > 0) nonEmpty++;
  }
  expect(different).toEqual([]);
  // Guards against a list of queries that matches nothing and so proves nothing.
  expect(nonEmpty).toBeGreaterThan(queries.length - 6);
});

for (const demo of ['html', 'blazor']) {
  test(`/demo/${demo} shows the same first page from the server as the browser does`, async ({
    page,
    context,
  }) => {
    const other = await context.newPage();
    await page.goto('/demo/html?source=browser');
    await other.goto(`/demo/${demo}?source=server`);
    const shown = async (table: Page, asked: TableQuery) => {
      await table.locator('data-table').evaluate((element, asked) => {
        (element as unknown as { query: unknown }).query = asked;
      }, asked);
      await expect(table.getByTestId('table-loading')).toHaveCount(0);
      return {
        info: await table.getByTestId('page-info').textContent(),
        cells: await table.getByTestId('cell').allTextContents(),
      };
    };
    await expect(page.getByTestId('row')).toHaveCount(25);
    await expect(other.getByTestId('row')).toHaveCount(25);

    for (const asked of queries.filter((_, index) => index % 4 === 1)) {
      const paged = { ...asked, pageSize: 25 as const };
      const browser = await shown(page, paged);
      await expect.poll(() => shown(other, paged)).toEqual(browser);
    }
  });
}
