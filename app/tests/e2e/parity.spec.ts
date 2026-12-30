/**
 * The server (C#) has to give the same rows in the same order as the browser engine (TypeScript),
 * for the same choices. Both run on the orders of the demo.
 */
import { readFileSync } from 'node:fs';
import { expect, test, type APIRequestContext } from '@playwright/test';
import { applyQuery } from '../../packages/data-table/src/engine.ts';
import type { Filter, Query } from '../../packages/data-table/src/types.ts';
import { columns } from '../../demo/web/shared/orders.js';

interface Order {
  id: string;
}
const orders: Order[] = JSON.parse(readFileSync(new URL('../../data/orders.json', import.meta.url), 'utf8'));

const base: Query = { search: '', filters: [], sort: null, page: 1, pageSize: 'all' };

async function expectSame(request: APIRequestContext, query: Query): Promise<void> {
  const response = await request.post('/api/orders', { data: query });
  expect(response.status()).toBe(200);
  const server = (await response.json()) as { rows: Order[]; total: number };
  const browser = applyQuery(orders, columns, query);
  const about = JSON.stringify(query);
  expect(server.total, about).toBe(browser.total);
  expect(server.rows.map((row) => row.id), about).toEqual(browser.rows.map((row) => (row as Order).id));
}

test('sorts every column the same way in both directions', async ({ request }) => {
  for (const { field } of columns) {
    for (const direction of ['asc', 'desc'] as const) {
      await expectSame(request, { ...base, sort: { field, direction } });
    }
  }
});

test('gives the same rows for 300 mixed queries', async ({ request }) => {
  test.setTimeout(120_000);
  // The same queries on every run.
  let state = 7;
  const random = () => ((state = (state * 48271) % 2147483647) - 1) / 2147483646;
  const pick = <T>(list: readonly T[]) => list[Math.floor(random() * list.length)]!;
  const maybe = () => random() < 0.3;
  const day = () => new Date(Date.UTC(2026, 0, 1 + Math.floor(random() * 360))).toISOString().slice(0, 10);
  const amount = () => Math.floor(random() * 40000 * 2) / 2;

  const texts = ['a', 'BERG', 'ö', 'å', 'é', 'ord-000', 'land', 'de v', '<b>', 'son', ' ', 'zzz', '.'];
  const statuses = ['New', 'Packed', 'Shipped', 'Delivered', 'Returned'];

  for (let run = 0; run < 300; run++) {
    const filters: Filter[] = [];
    if (maybe()) filters.push({ type: 'text', field: pick(['id', 'customer', 'country']), text: pick(texts) });
    if (maybe()) filters.push({ type: 'choices', field: 'status', values: statuses.filter(() => random() < 0.5).concat(pick(statuses)) });
    if (maybe()) filters.push({ type: 'date', field: pick(['ordered', 'delivered']), ...(random() < 0.7 ? { from: day() } : {}), to: day() });
    if (maybe()) filters.push({ type: 'number', field: 'total', from: amount(), ...(random() < 0.5 ? { to: amount() * 3 } : {}) });
    await expectSame(request, {
      search: maybe() ? pick(texts) : '',
      filters,
      sort: random() < 0.8 ? { field: pick(columns).field, direction: pick(['asc', 'desc'] as const) } : null,
      page: 1 + Math.floor(random() * 5),
      pageSize: pick([10, 25, 50, 100]),
    });
  }
});

test('gives the last page for a page after it', async ({ request }) => {
  await expectSame(request, { ...base, page: 9999, pageSize: 25 });
  await expectSame(request, { ...base, search: 'zzz', page: 3, pageSize: 25 });
});

test('refuses a query that it cannot answer', async ({ request }) => {
  const bad = [
    { ...base, sort: { field: 'nothing', direction: 'asc' } },
    { ...base, filters: [{ type: 'number', field: 'customer', from: 1 }] },
    { ...base, filters: [{ type: 'unknown', field: 'total' }] },
    { ...base, pageSize: 0 },
    { ...base, pageSize: 'many' },
  ];
  for (const query of bad) {
    expect((await request.post('/api/orders', { data: query })).status(), JSON.stringify(query)).toBe(400);
  }
});
