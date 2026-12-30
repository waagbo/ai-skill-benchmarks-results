import assert from 'node:assert/strict';
import { test } from 'node:test';
import { applyQuery, filterRows, lastPage, sortRows } from '../src/engine.ts';
import { emptyQuery } from '../src/query.ts';
import type { Column, Query, Sort } from '../src/types.ts';

const columns: Column[] = [
  { field: 'name', header: 'Name' },
  { field: 'status', header: 'Status', type: 'status', choices: ['New', 'Packed', 'Shipped'] },
  { field: 'sent', header: 'Sent', type: 'date' },
  { field: 'total', header: 'Total', type: 'number' },
];

const rows = [
  { name: 'Östberg', status: 'Shipped', sent: '2026-02-01', total: 20 },
  { name: 'Zielinski', status: 'New', sent: null, total: 5 },
  { name: 'de Vries', status: 'Packed', sent: '2026-01-15', total: 20 },
  { name: 'Åsgård', status: 'New', sent: '2026-03-01', total: null },
  { name: 'Berg', status: 'Shipped', sent: null, total: 100 },
];

const names = (list: readonly (typeof rows)[number][]) => list.map((row) => row.name);
const sorted = (field: string, direction: Sort['direction']) =>
  names(sortRows(rows, columns, { field, direction }));
const query = (patch: Partial<Query>): Query => ({ ...emptyQuery(), ...patch });

test('text sorts by the alphabet, with accented letters next to their base letter', () => {
  assert.deepEqual(sorted('name', 'asc'), ['Åsgård', 'Berg', 'de Vries', 'Östberg', 'Zielinski']);
  assert.deepEqual(sorted('name', 'desc'), ['Zielinski', 'Östberg', 'de Vries', 'Berg', 'Åsgård']);
});

test('numbers sort by value, rows with the same value keep their order, empty comes last', () => {
  assert.deepEqual(sorted('total', 'asc'), ['Zielinski', 'Östberg', 'de Vries', 'Berg', 'Åsgård']);
  assert.deepEqual(sorted('total', 'desc'), ['Berg', 'Östberg', 'de Vries', 'Zielinski', 'Åsgård']);
});

test('dates without a value come last in both directions, in their original order', () => {
  assert.deepEqual(sorted('sent', 'asc'), ['de Vries', 'Östberg', 'Åsgård', 'Zielinski', 'Berg']);
  assert.deepEqual(sorted('sent', 'desc'), ['Åsgård', 'Östberg', 'de Vries', 'Zielinski', 'Berg']);
});

test('a status sorts in the order of its choices', () => {
  assert.deepEqual(sorted('status', 'asc'), ['Zielinski', 'Åsgård', 'de Vries', 'Östberg', 'Berg']);
  assert.deepEqual(sorted('status', 'desc'), ['Östberg', 'Berg', 'de Vries', 'Zielinski', 'Åsgård']);
});

test('a status without declared choices sorts as text', () => {
  const plain: Column[] = [{ field: 'status', header: 'Status', type: 'status' }];
  const result = sortRows(rows, plain, { field: 'status', direction: 'asc' });
  assert.deepEqual(result.map((row) => row.status), ['New', 'New', 'Packed', 'Shipped', 'Shipped']);
});

test('without a sort order the rows keep their original order', () => {
  assert.equal(sortRows(rows, columns, null), rows);
});

test('search looks in text columns only and ignores case', () => {
  assert.deepEqual(names(filterRows(rows, columns, 'BERG', [])), ['Östberg', 'Berg']);
  assert.deepEqual(filterRows(rows, columns, 'shipped', []), []);
  assert.deepEqual(filterRows(rows, columns, '100', []), []);
  assert.deepEqual(names(filterRows(rows, columns, 'å', [])), ['Åsgård']);
});

test('a range includes both ends, and leaves out rows without a value', () => {
  assert.deepEqual(
    names(filterRows(rows, columns, '', [{ type: 'number', field: 'total', from: 5, to: 20 }])),
    ['Östberg', 'Zielinski', 'de Vries'],
  );
  assert.deepEqual(
    names(filterRows(rows, columns, '', [{ type: 'date', field: 'sent', from: '2026-01-15', to: '2026-02-01' }])),
    ['Östberg', 'de Vries'],
  );
  assert.deepEqual(
    names(filterRows(rows, columns, '', [{ type: 'date', field: 'sent', to: '2026-12-31' }])),
    ['Östberg', 'de Vries', 'Åsgård'],
  );
});

test('a date with a time counts as its day', () => {
  const stamped = [{ sent: '2026-02-01T23:59:00Z' }];
  const result = filterRows(stamped, columns, '', [{ type: 'date', field: 'sent', from: '2026-02-01', to: '2026-02-01' }]);
  assert.equal(result.length, 1);
});

test('a row has to match the search and every filter', () => {
  const result = filterRows(rows, columns, 'berg', [
    { type: 'choices', field: 'status', values: ['Shipped', 'New'] },
    { type: 'number', field: 'total', from: 50 },
  ]);
  assert.deepEqual(names(result), ['Berg']);
});

test('a text filter finds a part of the value and ignores case', () => {
  assert.deepEqual(names(filterRows(rows, columns, '', [{ type: 'text', field: 'name', text: 'VRI' }])), ['de Vries']);
});

test('pages come from the matching and sorted rows', () => {
  const page = applyQuery(rows, columns, query({ sort: { field: 'name', direction: 'asc' }, page: 2, pageSize: 2 }));
  assert.deepEqual(names(page.rows), ['de Vries', 'Östberg']);
  assert.equal(page.total, 5);
});

test('a page after the last one gives the last page', () => {
  assert.deepEqual(names(applyQuery(rows, columns, query({ page: 9, pageSize: 2 })).rows), ['Berg']);
  assert.deepEqual(applyQuery(rows, columns, query({ search: 'xyz', page: 3 })), { rows: [], total: 0 });
  assert.equal(applyQuery(rows, columns, query({ pageSize: 'all' })).rows.length, 5);
});

test('a table without rows has one page', () => {
  assert.equal(lastPage(0, 25), 1);
  assert.equal(lastPage(26, 25), 2);
  assert.equal(lastPage(10000, 'all'), 1);
});
