import { describe, expect, test } from 'vitest';
import { createSearch } from '../src/model/search.js';
import type { Column, NestedTable } from '../src/types.js';

const columns: Column[] = [
  { field: 'id', header: 'Id' },
  { field: 'customer', header: 'Customer' },
  { field: 'total', header: 'Total', type: 'number' },
  { field: 'state', header: 'State', type: 'status' },
];
const nested: NestedTable = {
  field: 'parts',
  label: 'Parts',
  columns: [{ field: 'code', header: 'Code' }],
  nested: { field: 'items', label: 'Items', columns: [{ field: 'product', header: 'Product' }] },
};
const rows = [
  {
    id: 'A-1',
    customer: 'Östberg',
    total: 123,
    state: 'New',
    parts: [{ code: 'P-9', items: [{ product: 'Desk lamp' }] }],
  },
  { id: 'A-2', customer: 'Berg', total: 7, state: 'Done', parts: [] },
  { id: 'A-3', customer: null },
];
const search = createSearch(rows, columns, nested);
const found = (text: string) => rows.filter((_, index) => search(text)?.(index) ?? true).map((row) => row.id);

describe('createSearch', () => {
  test('finds part of a text value, whatever the case and outer spaces', () => {
    expect(found('  BERG ')).toEqual(['A-1', 'A-2']);
  });

  test('looks in the rows nested under a row, at both levels', () => {
    expect(found('p-9')).toEqual(['A-1']);
    expect(found('desk la')).toEqual(['A-1']);
  });

  test('does not fold accents', () => {
    expect(found('ostberg')).toEqual([]);
  });

  test('looks at text columns only', () => {
    expect([found('123'), found('new')]).toEqual([[], []]);
  });

  test('does not match across two values', () => {
    expect(found('1östberg')).toEqual([]);
    expect(found('a-1 östberg')).toEqual([]);
  });

  test('keeps every row when there is nothing to search for', () => {
    expect(search('   ')).toBeUndefined();
  });
});
