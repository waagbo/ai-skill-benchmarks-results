// The browser and the server must give the same rows in the same order for the same choices.
import { expect, test } from '@playwright/test';
import { orders } from '../../data/generate.mjs';
import { Engine } from '../../packages/data-table/dist/esm/query.js';
import { columns } from '../../demo/DemoSite/wwwroot/demo/orders.js';

let state = 1;
const random = () => (state = (state * 48271) % 2147483647) / 2147483647;
const pick = <T>(list: T[]) => list[Math.floor(random() * list.length)]!;
const maybe = <T>(chance: number, value: () => T) => (random() < chance ? value() : undefined);
const date = () => `2026-${String(1 + Math.floor(random() * 12)).padStart(2, '0')}-${String(1 + Math.floor(random() * 28)).padStart(2, '0')}`;

function randomQuery() {
  const range = <T>(value: () => T) => ({ from: maybe(0.7, value) ?? null, to: maybe(0.7, value) ?? null });
  const filters: Record<string, object> = {};
  const add = (field: string, chance: number, filter: () => object) => {
    if (random() < chance) filters[field] = filter();
  };
  add('id', 0.1, () => ({ type: 'text', value: pick(['1', 'ORD-0', '99', 'ord-00']) }));
  add('customer', 0.2, () => ({ type: 'text', value: pick(['berg', 'ÖST', 'å', 'a', ' b', '<b>', 'van d']) }));
  add('country', 0.2, () => ({ type: 'text', value: pick(['land', 'n', 'Den']) }));
  add('status', 0.3, () => ({ type: 'status', values: [...new Set([pick(['New', 'Packed']), pick(['Shipped', 'Delivered', 'Returned'])])] }));
  add('ordered', 0.2, () => ({ type: 'date', ...range(date) }));
  add('delivered', 0.2, () => ({ type: 'date', ...range(date) }));
  add('total', 0.3, () => ({ type: 'number', ...range(() => pick([0, 260, 1000, 5000, 19909.5, 20000, 45000])) }));
  return {
    search: maybe(0.4, () => pick(['berg', 'Berg', 'ø', 'ö', 'sweden', 'ORD-001', 'a', '&', 'ås', 'no such thing'])) ?? '',
    filters,
    sort: maybe(0.8, () => ({ field: pick(columns.map((column: { field: string }) => column.field)), direction: pick(['asc', 'desc']) })) ?? null,
    page: pick([1, 1, 2, 7]),
    pageSize: pick([10, 25, 100, 'all'] as const),
  };
}

test('300 random queries give the same rows from the engine of the component and from the server', async ({ request }) => {
  test.setTimeout(180_000);
  const all = orders();
  const engine = new Engine(all, columns);
  for (let number = 0; number < 300; number++) {
    const query = randomQuery();
    const matches = engine.run(query.search, query.filters as never, query.sort as never) as { id: string }[];
    const size = query.pageSize === 'all' ? matches.length : query.pageSize;
    const start = query.pageSize === 'all' ? 0 : (query.page - 1) * size;
    if (query.pageSize === 'all') query.page = 1;

    const response = await request.post('/api/orders', { data: query });
    expect(response.status(), JSON.stringify(query)).toBe(200);
    const result = (await response.json()) as { total: number; rows: { id: string }[] };
    expect(result.total, JSON.stringify(query)).toBe(matches.length);
    expect(result.rows.map(row => row.id), JSON.stringify(query)).toEqual(matches.slice(start, start + size).map(row => row.id));
  }
});
