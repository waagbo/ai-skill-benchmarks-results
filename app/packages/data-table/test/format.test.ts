import assert from 'node:assert/strict';
import { test } from 'node:test';
import { describeFilter, formatPageInfo, formatValue } from '../src/format.ts';
import { nextSort, withFilter } from '../src/query.ts';
import type { Column } from '../src/types.ts';

const total: Column = { field: 'total', header: 'Total', type: 'number', decimals: 2 };
const ordered: Column = { field: 'ordered', header: 'Ordered', type: 'date' };
const status: Column = { field: 'status', header: 'Status', type: 'status', choices: ['New', { value: 'x', label: 'Gone' }] };
const customer: Column = { field: 'customer', header: 'Customer' };

test('values are formatted to fit their type', () => {
  assert.equal(formatValue(total, 19974), '19,974.00');
  assert.equal(formatValue({ field: 'w', header: 'W', type: 'number', decimals: 1 }, 12), '12.0');
  assert.equal(formatValue({ field: 'q', header: 'Q', type: 'number' }, 1234.5678), '1,234.5678');
  assert.equal(formatValue(ordered, '2026-09-05'), '5 Sep 2026');
  assert.equal(formatValue(status, 'x'), 'Gone');
  assert.equal(formatValue(customer, '<b>&</b>'), '<b>&</b>');
});

test('a missing value has no text, and zero is a value', () => {
  for (const column of [total, ordered, status, customer]) {
    assert.equal(formatValue(column, null), null);
    assert.equal(formatValue(column, undefined), null);
    assert.equal(formatValue(column, ''), null);
  }
  assert.equal(formatValue(total, 0), '0.00');
});

test('an active filter is described with its column', () => {
  assert.equal(describeFilter(customer, { type: 'text', field: 'customer', text: 'berg' }), 'Customer: “berg”');
  assert.equal(describeFilter(status, { type: 'choices', field: 'status', values: ['New', 'x'] }), 'Status: New, Gone');
  assert.equal(describeFilter(total, { type: 'number', field: 'total', from: 5000, to: 20000 }), 'Total: 5,000.00 – 20,000.00');
  assert.equal(describeFilter(total, { type: 'number', field: 'total', from: 0 }), 'Total: from 0.00');
  assert.equal(describeFilter(ordered, { type: 'date', field: 'ordered', to: '2026-01-31' }), 'Ordered: up to 31 Jan 2026');
});

test('the page info says which rows are shown', () => {
  assert.equal(formatPageInfo(1, 25, 246), '1–25 of 246');
  assert.equal(formatPageInfo(10, 25, 246), '226–246 of 246');
  assert.equal(formatPageInfo(1, 'all', 10000), '1–10,000 of 10,000');
  assert.equal(formatPageInfo(1, 25, 0), '0–0 of 0');
});

test('the sort order goes ascending, descending, original', () => {
  const ascending = nextSort(null, 'total');
  const descending = nextSort(ascending, 'total');
  assert.deepEqual(ascending, { field: 'total', direction: 'asc' });
  assert.deepEqual(descending, { field: 'total', direction: 'desc' });
  assert.equal(nextSort(descending, 'total'), null);
  assert.deepEqual(nextSort(descending, 'status'), { field: 'status', direction: 'asc' });
});

test('filters are kept in the order of the columns, and empty ones are dropped', () => {
  const columns = [customer, status, total];
  let filters = withFilter([], columns, 'total', { type: 'number', field: 'total', from: 1 });
  filters = withFilter(filters, columns, 'customer', { type: 'text', field: 'customer', text: 'a' });
  assert.deepEqual(filters.map((filter) => filter.field), ['customer', 'total']);
  filters = withFilter(filters, columns, 'customer', { type: 'text', field: 'customer', text: '' });
  filters = withFilter(filters, columns, 'total', { type: 'number', field: 'total', from: undefined });
  assert.deepEqual(filters, []);
});
