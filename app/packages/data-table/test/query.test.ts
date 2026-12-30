import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { RowIndex, sortRows } from '../src/query.ts';
import type { Column, NestedTable, View } from '../src/types.ts';
import { columns, nested } from '../../../demo/shared/columns.ts';
// @ts-expect-error The data generator is plain JavaScript.
import { orders } from '../../../data/generate.mjs';

interface Order { id: string }
interface Case { name: string; query: Partial<View>; ids: string[] }
interface DemoCase { name: string; query: Partial<View>; total: number; first?: string[] }
const shared = JSON.parse(readFileSync(new URL('../../../tests/shared/query-cases.json', import.meta.url), 'utf8')) as {
  rows: Order[]; cases: Case[]; demoCases: DemoCase[];
};

const view = (query: Partial<View>): View => ({ search: '', filters: {}, sort: [], page: 1, pageSize: 'all', ...query });

const index = new RowIndex(shared.rows, columns, nested);
for (const c of shared.cases) {
  test(c.name, () => {
    assert.deepEqual(index.query(view(c.query)).map(r => r.id), c.ids);
  });
}

const demoIndex = new RowIndex(orders() as Order[], columns, nested);
for (const c of shared.demoCases) {
  test(c.name, () => {
    const found = demoIndex.query(view(c.query));
    assert.equal(found.length, c.total);
    if (c.first) assert.deepEqual(found.slice(0, c.first.length).map(r => r.id), c.first);
  });
}

test('a query leaves the rows of the application as they were', () => {
  const rows = [...shared.rows];
  new RowIndex(rows, columns, nested).query(view({ sort: [{ field: 'customer', direction: 'asc' }] }));
  assert.deepEqual(rows, shared.rows);
});

test('a filter or a sort order for an unknown column changes nothing', () => {
  const found = index.query(view({ filters: { nope: { text: 'x' } }, sort: [{ field: 'nope', direction: 'desc' }] }));
  assert.equal(found.length, shared.rows.length);
});

test('nested rows sort by the same rules', () => {
  const items = [{ product: 'b', price: 2 }, { product: 'Å', price: null }, { product: 'a', price: 2 }];
  const itemColumns = (nested as NestedTable).nested!.columns as Column[];
  assert.deepEqual(
    sortRows(items, itemColumns, [{ field: 'price', direction: 'desc' }, { field: 'product', direction: 'asc' }]).map(i => i.product),
    ['a', 'b', 'Å'],
  );
});

test('a filter of the wrong kind from the application breaks nothing', () => {
  const rows = [{ id: 'A', customer: 'Room 12', status: 'New' }, { id: 'B', customer: 'Berg', status: 'Shipped' }];
  const wrong = new RowIndex(rows, columns);
  const found = (filters: object) => wrong.query(view({ filters: filters as View['filters'] })).map(r => r.id);
  // A number where text goes is read as that text, as a server is told it.
  assert.deepEqual(found({ customer: { text: 12 } }), ['A']);
  // One status where a list goes chooses nothing: it is not a list of its letters.
  assert.deepEqual(found({ status: { values: 'New' } }), ['A', 'B']);
});
