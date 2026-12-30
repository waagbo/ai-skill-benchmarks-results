// Many views, each asked of the server and of the component's own engine: the same rows in
// the same order. The shared cases show each rule; this looks for what they leave out.
import { expect, test } from '@playwright/test';
import { RowIndex } from '../../packages/data-table/src/query.ts';
import type { View } from '../../packages/data-table/src/types.ts';
import { columns, nested } from '../../demo/shared/columns.ts';
import { allOrders } from './fixture.ts';

let state = 7;
const random = (below: number) => (state = (state * 48271) % 2147483647) % below;
const pick = <T>(list: readonly T[]) => list[random(list.length)]!;
const some = <T>(list: readonly T[], most: number) => [...new Set(Array.from({ length: random(most + 1) }, () => pick(list)))];
const day = () => `2026-${String(1 + random(12)).padStart(2, '0')}-${String(1 + random(28)).padStart(2, '0')}`;
const TEXTS = ['a', 'BERG', 'ö', 'å', 'ø', 'o', 'lamp', 'shp-00', 'itm-000', ' ', '-1', 'DHL', 'land', '<b>', 'é', 'ß'];

function view(): View {
  const filters: View['filters'] = {};
  if (!random(3)) filters[pick(['id', 'customer', 'country'])] = { text: pick(TEXTS) };
  if (!random(3)) filters.status = { values: some(['New', 'Packed', 'Shipped', 'Delivered', 'Returned'], 3) };
  if (!random(3)) filters.total = { ...(random(2) && { from: random(20000) }), ...(random(2) && { to: random(40000) + 0.5 }) };
  if (!random(4)) filters[pick(['ordered', 'delivered'])] = { ...(random(2) && { from: day() }), ...(random(2) && { to: day() }) };
  const sort = some(columns.map(c => c.field), 3).map(field => ({ field, direction: pick(['asc', 'desc'] as const) }));
  return { search: random(2) ? pick(TEXTS) : '', filters, sort, page: 1 + random(5), pageSize: pick([10, 25, 100] as const) };
}

const index = new RowIndex(allOrders, columns, nested);

test('the server and the browser give the same rows in the same order', async ({ request }) => {
  for (let i = 0; i < 200; i++) {
    const asked = view();
    const response = await request.post('/api/orders/query', { data: asked });
    expect(response.status(), JSON.stringify(asked)).toBe(200);
    const page = (await response.json()) as { total: number; rows: { id: string }[] };
    const all = index.query(asked);
    const start = (asked.page - 1) * (asked.pageSize as number);
    expect(page.total, JSON.stringify(asked)).toBe(all.length);
    expect(page.rows.map(r => r.id), JSON.stringify(asked)).toEqual(all.slice(start, start + (asked.pageSize as number)).map(r => r.id));
  }
});
