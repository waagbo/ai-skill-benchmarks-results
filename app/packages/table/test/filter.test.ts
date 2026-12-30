import { describe, expect, test } from 'vitest';
import { createFilter } from '../src/model/filter.js';
import { createLocalSource } from '../src/model/local-source.js';
import { defaultQuery } from '../src/model/query.js';
import type { Column, Filter, Row } from '../src/types.js';

const columns: Column[] = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
  { field: 'day', header: 'Day', type: 'date' },
  { field: 'state', header: 'State', type: 'status', choices: [{ value: 'New' }, { value: 'Done' }] },
];
const rows = [
  { name: 'Östberg', price: 10, day: '2026-01-01', state: 'New' },
  { name: 'Berg', price: 20, day: '2026-02-01', state: 'Done' },
  { name: null, price: null, day: null, state: null },
  { name: 'Lund', price: 30, day: '2026-03-01', state: 'New' },
];
const filter = createFilter(rows, columns);
const found = (...filters: Filter[]) =>
  rows.map((_, index) => index).filter((index) => filter(filters)?.(index) ?? true);
const range = (field: string, from: number | string | null, to: number | string | null): Filter => ({
  field,
  type: 'range',
  from,
  to,
});

describe('createFilter', () => {
  test('finds text a value contains, whatever the case and outer spaces', () => {
    expect(found({ field: 'name', type: 'text', text: ' BERG ' })).toEqual([0, 1]);
  });

  test('takes any of the chosen values', () => {
    expect(found({ field: 'state', type: 'choices', values: ['New'] })).toEqual([0, 3]);
    expect(found({ field: 'state', type: 'choices', values: ['New', 'Done'] })).toEqual([0, 1, 3]);
  });

  test('includes both ends of a range, and is open where an end is missing', () => {
    expect(found(range('price', 10, 20))).toEqual([0, 1]);
    expect(found(range('price', 20, null))).toEqual([1, 3]);
    expect(found(range('day', null, '2026-02-01'))).toEqual([0, 1]);
  });

  test('matches nothing when from is above to', () => {
    expect(found(range('price', 30, 10))).toEqual([]);
  });

  test('never matches a row without a value', () => {
    expect(found(range('price', -1e9, null))).not.toContain(2);
    expect(found(range('day', null, '9999-12-31'))).not.toContain(2);
    expect(found({ field: 'name', type: 'text', text: 'n' })).toEqual([3]);
  });

  test('asks for every filter to match', () => {
    expect(found(range('price', 10, 20), { field: 'state', type: 'choices', values: ['Done'] })).toEqual([1]);
  });
});

test('gives the 246 orders of the reference, ORD-06499 first', async () => {
  // Loaded this way because the generator is given as plain JavaScript.
  const generator = new URL('../../../data/generate.mjs', import.meta.url).href;
  const shared = new URL('../../../site/shared/orders.js', import.meta.url).href;
  const orders = ((await import(generator)) as { orders(): Row[] }).orders();
  const table = (await import(shared)) as { columns: Column[] };

  const result = createLocalSource(
    orders,
    table.columns,
  )({
    ...defaultQuery(),
    search: 'berg',
    filters: [
      { field: 'status', type: 'choices', values: ['Shipped', 'Delivered'] },
      range('total', 5000, 20000),
    ],
    sort: [{ field: 'total', direction: 'descending' }],
  });

  expect(result.total).toBe(246);
  expect((result.rows[0] as { id: string }).id).toBe('ORD-06499');
});

test('takes a date with a time as its date, so that both ends of a range belong to it', () => {
  const timed = createFilter([{ day: '2026-02-01T23:59:59' }], columns);

  expect(timed([range('day', '2026-02-01', '2026-02-01')])?.(0)).toBe(true);
  expect(timed([range('day', null, '2026-01-31')])?.(0)).toBe(false);
});
