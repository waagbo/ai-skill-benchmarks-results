import { test } from 'node:test';
import assert from 'node:assert/strict';
import { clickSort, pageInfo, filterLabel, normalizeView, sameValue } from '../src/view.ts';
import { columns } from '../../../demo/shared/columns.ts';
import type { SortColumn } from '../src/types.ts';

const sort = (...s: string[]): SortColumn[] => s.map(x => ({ field: x.split(' ')[0]!, direction: (x.split(' ')[1] ?? 'asc') as 'asc' | 'desc' }));
const column = (field: string) => columns.find(c => c.field === field)!;

test('clicks on a heading go ascending, descending, original order', () => {
  let order = clickSort([], 'total', false);
  assert.deepEqual(order, sort('total asc'));
  order = clickSort(order, 'total', false);
  assert.deepEqual(order, sort('total desc'));
  assert.deepEqual(clickSort(order, 'total', false), []);
});

test('a click on another column sorts by that column alone', () => {
  assert.deepEqual(clickSort(sort('total desc'), 'customer', false), sort('customer'));
});

test('a click on one of several sorted columns sorts by it alone, ascending', () => {
  assert.deepEqual(clickSort(sort('country', 'total desc'), 'total', false), sort('total'));
});

test('Shift-click adds a column last, turns it in place, then removes it', () => {
  let order = clickSort(sort('country'), 'total', true);
  order = clickSort(order, 'customer', true);
  assert.deepEqual(order, sort('country', 'total', 'customer'));
  order = clickSort(order, 'total', true);
  assert.deepEqual(order, sort('country', 'total desc', 'customer'));
  assert.deepEqual(clickSort(order, 'total', true), sort('country', 'customer'));
});

test('page info counts the rows of the page', () => {
  assert.deepEqual(pageInfo(10000, 1, 25), { page: 1, last: 400, start: 0, end: 25 });
  assert.deepEqual(pageInfo(246, 10, 25), { page: 10, last: 10, start: 225, end: 246 });
  assert.deepEqual(pageInfo(0, 1, 25), { page: 1, last: 1, start: 0, end: 0 });
  assert.deepEqual(pageInfo(10000, 1, 'all'), { page: 1, last: 1, start: 0, end: 10000 });
});

test('a page past the end is the last page', () => {
  assert.equal(pageInfo(100, 99, 10).page, 10);
  assert.equal(pageInfo(100, -3, 10).page, 1);
});

test('active filters read like the ones in the reference', () => {
  assert.equal(filterLabel(column('customer'), { text: 'berg' }), 'Customer: “berg”');
  assert.equal(filterLabel(column('status'), { values: ['Delivered', 'Shipped'] }), 'Status: Shipped, Delivered');
  assert.equal(filterLabel(column('total'), { from: 5000, to: 20000 }), 'Total: 5,000.00 – 20,000.00');
  assert.equal(filterLabel(column('total'), { from: 5000 }), 'Total: from 5,000.00');
  assert.equal(filterLabel(column('ordered'), { to: '2026-03-01' }), 'Ordered: to 1 Mar 2026');
  assert.equal(filterLabel(column('total'), { from: 5000, to: 20000 }, 'da-DK'), 'Total: 5.000,00 – 20.000,00');
});

test('a view from an application is made whole and safe', () => {
  assert.deepEqual(
    normalizeView({ sort: sort('total desc', 'total asc'), page: 2.7, pageSize: 33 as never, search: null as never, filters: null as never }),
    { sort: sort('total desc'), page: 2, search: '', filters: {} },
  );
});

test('two equal values are the same, whatever the order of their keys', () => {
  assert.ok(sameValue({ total: { from: 1, to: 2 } }, { total: { to: 2, from: 1 } }));
  assert.ok(!sameValue(sort('a', 'b'), sort('b', 'a')));
});
