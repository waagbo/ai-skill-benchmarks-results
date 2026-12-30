import assert from 'node:assert/strict';
import { test } from 'node:test';
import { filterRows, pageCount, queryRows, sortRows } from '../../packages/data-table/src/query.ts';
import type { Column, Query } from '../../packages/data-table/src/types.ts';
import { formatValue } from '../../packages/data-table/src/values.ts';

const columns: Column[] = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number', decimals: 2 },
  { field: 'day', header: 'Day', type: 'date' },
  { field: 'state', header: 'State', type: 'status', choices: ['b', { value: 'a', label: 'Zulu' }] },
];

const rows = [
  { id: 1, name: 'Åsa', price: 10, day: '2026-03-02', state: 'a' },
  { id: 2, name: 'berg', price: 5, day: null, state: 'b' },
  { id: 3, name: 'Östberg', price: null, day: '2026-01-31', state: 'a' },
  { id: 4, name: 'Anna', price: 10, day: '2026-03-01', state: 'b' },
  { id: 5, name: '', price: 0, day: '2026-03-02T10:00:00', state: null },
];

const ids = (result: ReadonlyArray<{ id: number }>) => result.map((row) => row.id);
const query = (part: Partial<Query>): Query => ({ search: '', filters: [], sort: null, page: 1, pageSize: null, ...part });

test('the search looks in text columns only and ignores case', () => {
  assert.deepEqual(ids(filterRows(rows, columns, query({ search: 'BERG' }))), [2, 3]);
  assert.deepEqual(ids(filterRows(rows, columns, query({ search: '10' }))), []);
});

test('both ends belong to a range, and rows without a value match no filter', () => {
  const price = filterRows(rows, columns, query({ filters: [{ type: 'number', field: 'price', from: 0, to: 5 }] }));
  assert.deepEqual(ids(price), [2, 5]);
  const day = filterRows(rows, columns, query({ filters: [{ type: 'date', field: 'day', from: '2026-03-01', to: '2026-03-02' }] }));
  assert.deepEqual(ids(day), [1, 4, 5]);
  const open = filterRows(rows, columns, query({ filters: [{ type: 'date', field: 'day', from: null, to: '2026-01-31' }] }));
  assert.deepEqual(ids(open), [3]);
});

test('search and filters of several columns have to match together', () => {
  const found = filterRows(
    rows,
    columns,
    query({
      search: 'a',
      filters: [
        { type: 'choices', field: 'state', values: ['a', 'b'] },
        { type: 'number', field: 'price', from: 10, to: null },
      ],
    }),
  );
  assert.deepEqual(ids(found), [1, 4]);
});

test('equal rows keep their order in both directions, and empty values come last', () => {
  assert.deepEqual(ids(sortRows(rows, columns, { field: 'price', direction: 'asc' })), [5, 2, 1, 4, 3]);
  assert.deepEqual(ids(sortRows(rows, columns, { field: 'price', direction: 'desc' })), [1, 4, 2, 5, 3]);
});

test('text is sorted by the Unicode collation, status by its text', () => {
  assert.deepEqual(ids(sortRows(rows, columns, { field: 'name', direction: 'asc' })), [4, 1, 2, 3, 5]);
  // "b" comes before "Zulu", the label of "a".
  assert.deepEqual(ids(sortRows(rows, columns, { field: 'state', direction: 'asc' })), [2, 4, 1, 3, 5]);
});

test('sorting leaves the rows that were given as they are', () => {
  const before = ids(rows);
  sortRows(rows, columns, { field: 'name', direction: 'desc' });
  assert.deepEqual(ids(rows), before);
});

test('paging', () => {
  assert.equal(pageCount(0, 25), 1);
  assert.equal(pageCount(26, 25), 2);
  assert.equal(pageCount(10_000, null), 1);
  const page = queryRows(rows, columns, query({ page: 2, pageSize: 2 }));
  assert.deepEqual(ids(page.rows), [3, 4]);
  assert.equal(page.total, 5);
});

test('values are formatted by their type', () => {
  const [, price, day, state] = columns as [Column, Column, Column, Column];
  assert.equal(formatValue(5888, price), '5,888.00');
  assert.equal(formatValue(0, price), '0.00');
  assert.equal(formatValue(null, price), '–');
  assert.equal(formatValue('2026-09-08', day), '8 Sep 2026');
  assert.equal(formatValue(new Date(2026, 0, 1, 0, 30), day), '1 Jan 2026');
  assert.equal(formatValue('a', state), 'Zulu');
  assert.equal(formatValue('unknown', state), 'unknown');
  assert.equal(formatValue(1234.5, { field: 'n', header: 'N', type: 'number' }), '1,234.5');
});
