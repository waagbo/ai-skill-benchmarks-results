import { describe, expect, test } from 'vitest';
import { createSorter, nextSort } from '../src/model/sort.js';
import type { Column, SortEntry } from '../src/types.js';

const columns: Column[] = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
  { field: 'day', header: 'Day', type: 'date' },
  { field: 'state', header: 'State', type: 'status', choices: [{ value: 'New' }, { value: 'Done' }] },
];

function sorted(rows: object[], sort: SortEntry[], field = 'name'): unknown[] {
  return createSorter(rows, columns)(sort).map((index) => (rows[index] as Record<string, unknown>)[field]);
}
const by = (field: string, direction: SortEntry['direction'] = 'ascending') => ({ field, direction });
const named = (...names: (string | null)[]) => names.map((name) => ({ name }));

describe('createSorter', () => {
  test('sorts text by English collation', () => {
    const rows = named('Zielinski', 'Östberg', 'de Vries', 'Åsgård', 'Dahl', 'Aalto', 'Olsen');

    expect(sorted(rows, [by('name')])).toEqual([
      'Aalto',
      'Åsgård',
      'Dahl',
      'de Vries',
      'Olsen',
      'Östberg',
      'Zielinski',
    ]);
  });

  test('puts empty values last in both directions', () => {
    const rows = named(null, 'b', '', 'a');

    expect(sorted(rows, [by('name')])).toEqual(['a', 'b', null, '']);
    expect(sorted(rows, [by('name', 'descending')])).toEqual(['b', 'a', null, '']);
  });

  test('sorts numbers by size and dates by time', () => {
    const rows = [
      { price: 100, day: '2026-02-01' },
      { price: 9.5, day: '2025-12-31' },
      { price: -1, day: '2026-01-15' },
    ];

    expect(sorted(rows, [by('price')], 'price')).toEqual([-1, 9.5, 100]);
    expect(sorted(rows, [by('day', 'descending')], 'day')).toEqual([
      '2026-02-01',
      '2026-01-15',
      '2025-12-31',
    ]);
  });

  test('sorts a status by the order of its choices', () => {
    const rows = [{ state: 'Done' }, { state: 'Unknown' }, { state: 'New' }];

    expect(sorted(rows, [by('state')], 'state')).toEqual(['New', 'Done', 'Unknown']);
  });

  test('keeps the original order among equal rows, also descending', () => {
    const rows = [
      { name: 'first', price: 1 },
      { name: 'second', price: 2 },
      { name: 'third', price: 1 },
    ];

    expect(sorted(rows, [by('price', 'descending')])).toEqual(['second', 'first', 'third']);
  });

  test('sorts by each column in turn', () => {
    const rows = [
      { name: 'b', price: 1 },
      { name: 'a', price: 1 },
      { name: 'c', price: 2 },
    ];

    expect(sorted(rows, [by('price', 'descending'), by('name')])).toEqual(['c', 'a', 'b']);
  });

  test('leaves the rows as they are without a sort, and does not change them', () => {
    const rows = named('b', 'a');

    expect(sorted(rows, [])).toEqual(['b', 'a']);
    sorted(rows, [by('name')]);
    expect(rows).toEqual(named('b', 'a'));
  });
});

describe('nextSort', () => {
  test('steps one column through ascending, descending and the original order', () => {
    const first = nextSort([], 'name', false);
    const second = nextSort(first, 'name', false);

    expect(first).toEqual([by('name')]);
    expect(second).toEqual([by('name', 'descending')]);
    expect(nextSort(second, 'name', false)).toEqual([]);
  });

  test('leaves only the clicked column after a plain click', () => {
    expect(nextSort([by('price'), by('name')], 'name', false)).toEqual([by('name', 'descending')]);
    expect(nextSort([by('price')], 'name', false)).toEqual([by('name')]);
  });

  test('adds, turns and removes a column in place when adding', () => {
    const added = nextSort([by('price')], 'name', true);
    const turned = nextSort([...added, by('day')], 'name', true);

    expect(added).toEqual([by('price'), by('name')]);
    expect(turned).toEqual([by('price'), by('name', 'descending'), by('day')]);
    expect(nextSort(turned, 'name', true)).toEqual([by('price'), by('day')]);
  });
});

test('sorts dates with a time by their date, so that one day keeps the original order', () => {
  const rows = [{ day: '2026-02-01T18:00:00' }, { day: '2026-02-01T09:00:00' }, { day: '2026-01-31' }];

  expect(createSorter(rows, columns)([{ field: 'day', direction: 'ascending' }])).toEqual([2, 0, 1]);
});
