import { describe, expect, test } from 'vitest';
import { defaultQuery, effectiveQuery, mergeQuery } from '../src/model/query.js';
import type { Column, TableQuery } from '../src/types.js';

const columns: Column[] = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
  { field: 'sent', header: 'Sent', type: 'date' },
  { field: 'status', header: 'Status', type: 'status', choices: [{ value: 'New' }, { value: 'Sent' }] },
];
const onPage3: TableQuery = { ...defaultQuery(), page: 3 };

describe('mergeQuery', () => {
  test('starts with no search, filters or sort, on page 1 with 25 rows', () => {
    expect(defaultQuery()).toEqual({ search: '', filters: [], sort: [], page: 1, pageSize: 25 });
  });

  test('keeps the parts that are not given', () => {
    const current: TableQuery = { ...defaultQuery(), search: 'a', pageSize: 50 };

    expect(mergeQuery(current, { page: 2 })).toEqual({ ...current, page: 2 });
  });

  test.each<Partial<TableQuery>>([
    { search: 'b' },
    { filters: [{ field: 'name', type: 'text', text: 'b' }] },
    { sort: [{ field: 'name', direction: 'ascending' }] },
    { pageSize: 10 },
  ])('shows page 1 after a new %o without a page', (part) => {
    expect(mergeQuery(onPage3, part).page).toBe(1);
  });

  test('keeps the page when the parts given are the same as before', () => {
    expect(mergeQuery(onPage3, { search: '', sort: [], filters: [], pageSize: 25 }).page).toBe(3);
  });

  test('uses a page that is given with the change', () => {
    expect(mergeQuery(onPage3, { search: 'b', page: 2 }).page).toBe(2);
  });

  test('ignores values that make no sense', () => {
    const part = { search: 5, sort: 'name', page: 0, pageSize: 30, filters: [null] } as unknown;

    expect(mergeQuery(onPage3, part as Partial<TableQuery>)).toEqual(onPage3);
  });

  test('keeps one filter and one sort entry per column', () => {
    const merged = mergeQuery(defaultQuery(), {
      filters: [
        { field: 'name', type: 'text', text: 'a' },
        { field: 'name', type: 'text', text: 'b' },
      ],
      sort: [
        { field: 'name', direction: 'ascending' },
        { field: 'name', direction: 'descending' },
      ],
    });

    expect(merged.filters).toEqual([{ field: 'name', type: 'text', text: 'b' }]);
    expect(merged.sort).toEqual([{ field: 'name', direction: 'ascending' }]);
  });

  test('drops filters that filter nothing', () => {
    const merged = mergeQuery(defaultQuery(), {
      filters: [
        { field: 'name', type: 'text', text: '  ' },
        { field: 'status', type: 'choices', values: [] },
        { field: 'price', type: 'range', from: null, to: null },
      ],
    });

    expect(merged.filters).toEqual([]);
  });
});

describe('effectiveQuery', () => {
  const stored: TableQuery = {
    ...defaultQuery(),
    filters: [
      { field: 'name', type: 'text', text: 'a' },
      { field: 'name2', type: 'text', text: 'a' },
      { field: 'price', type: 'range', from: '2026-01-01', to: null },
      { field: 'sent', type: 'range', from: '2026-01-01', to: null },
      { field: 'status', type: 'text', text: 'New' },
    ],
    sort: [
      { field: 'gone', direction: 'ascending' },
      { field: 'price', direction: 'descending' },
    ],
  };

  test('ignores entries for unknown columns and of the wrong type for their column', () => {
    const query = effectiveQuery(stored, columns);

    expect(query.filters.map((filter) => filter.field)).toEqual(['name', 'sent']);
    expect(query.sort).toEqual([{ field: 'price', direction: 'descending' }]);
  });

  test('keeps everything while the columns have not arrived', () => {
    expect(effectiveQuery(stored, [])).toEqual(stored);
  });
});

test('keeps only the date of an end of a range that is given with a time', () => {
  const merged = mergeQuery(defaultQuery(), {
    filters: [{ field: 'sent', type: 'range', from: '2026-01-01T12:00:00Z', to: null }],
  });

  expect(merged.filters).toEqual([{ field: 'sent', type: 'range', from: '2026-01-01', to: null }]);
});
