// The rules of search, filters and sorting. Run `npm run build` first.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { orders } from '../../../data/generate.mjs';
import { Engine, sortKey, sortRows } from '../dist/esm/query.js';

const columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
  { field: 'day', header: 'Day', type: 'date' },
  { field: 'state', header: 'State', type: 'status', options: [{ value: 'new' }, { value: 'done' }] },
];
const rows = [
  { id: 1, name: 'Zebra', price: 20, day: '2026-02-01', state: 'done' },
  { id: 2, name: 'östberg', price: null, day: null, state: 'new' },
  { id: 3, name: 'Apple', price: 20, day: '2026-01-31', state: null },
  { id: 4, name: '', price: 5, day: '2026-03-01', state: 'other' },
  { id: 5, name: 'apple', price: 100, day: '2026-02-01', state: 'new' },
];
const ids = list => list.map(row => row.id);
const run = ({ search = '', filters = {}, sort = null }) => ids(new Engine(rows, columns).run(search, filters, sort));
const sorted = (field, direction) => ids(sortRows(rows, columns, { field, direction }));

test('search ignores case and looks in text columns only', () => {
  assert.deepEqual(run({ search: 'APP' }), [3, 5]);
  assert.deepEqual(run({ search: 'Ö' }), [2]);
  assert.deepEqual(run({ search: 'done' }), []);
  assert.deepEqual(run({ search: '2026' }), []);
});

test('ranges include both ends and never match a missing value', () => {
  assert.deepEqual(run({ filters: { price: { type: 'number', from: 5, to: 20 } } }), [1, 3, 4]);
  assert.deepEqual(run({ filters: { price: { type: 'number', to: 1000 } } }), [1, 3, 4, 5]);
  assert.deepEqual(run({ filters: { day: { type: 'date', from: '2026-02-01', to: '2026-02-01' } } }), [1, 5]);
});

test('filters and search all have to match', () => {
  const filters = { state: { type: 'status', values: ['new', 'done'] }, price: { type: 'number', from: 50 } };
  assert.deepEqual(run({ search: 'a', filters }), [5]);
});

test('equal values keep their original order and missing values come last, both ways', () => {
  assert.deepEqual(sorted('price', 'asc'), [4, 1, 3, 5, 2]);
  assert.deepEqual(sorted('price', 'desc'), [5, 1, 3, 4, 2]);
  assert.deepEqual(sorted('name', 'asc'), [3, 5, 2, 1, 4]);
  assert.deepEqual(sorted('name', 'desc'), [1, 2, 3, 5, 4]);
});

test('status sorts in the order of its options, then other values', () => {
  assert.deepEqual(sorted('state', 'asc'), [2, 5, 1, 4, 3]);
});

test('text sorts like English collation for the names in the orders', () => {
  const names = [...new Set(orders().map(order => order.customer))];
  const collator = new Intl.Collator('en');
  const byKey = [...names].sort((a, b) => (sortKey(a) < sortKey(b) ? -1 : sortKey(a) > sortKey(b) ? 1 : 0));
  assert.deepEqual(byKey, [...names].sort(collator.compare));
});
