import assert from 'node:assert/strict';
import { test } from 'node:test';
import { lastPage, runQuery, type Query } from '../../packages/element/src/query.ts';

const columns = [{ field: 'id', header: 'Id', type: 'number' as const }];
const rows = Array.from({ length: 30 }, (_, i) => ({ id: i + 1 }));

test('a page holds its rows in the original order, with the total of all rows', () => {
  const page = runQuery(rows, columns, { search: '', filters: [], sort: [], page: 1, pageSize: 25 });

  assert.deepEqual(page.rows, rows.slice(0, 25));
  assert.equal(page.total, 30);
});

test('a later page starts after the pages before it, and the last one holds what is left', () => {
  const second = runQuery(rows, columns, { search: '', filters: [], sort: [], page: 2, pageSize: 10 });
  assert.deepEqual(second.rows, [11, 12, 13, 14, 15, 16, 17, 18, 19, 20].map((id) => ({ id })));

  const last = runQuery(rows, columns, { search: '', filters: [], sort: [], page: 2, pageSize: 25 });
  assert.deepEqual(last.rows, [26, 27, 28, 29, 30].map((id) => ({ id })));
  assert.equal(last.total, 30);
});

test('a page past the end holds no rows but still gives the total', () => {
  assert.deepEqual(runQuery(rows, columns, { search: '', filters: [], sort: [], page: 4, pageSize: 10 }), { rows: [], total: 30 });
  assert.deepEqual(runQuery([], columns, { search: '', filters: [], sort: [], page: 1, pageSize: 10 }), { rows: [], total: 0 });
});

test('the last page holds the last row, and is the first when there are no rows', () => {
  assert.equal(lastPage(10_000, 25), 400);
  assert.equal(lastPage(26, 25), 2);
  assert.equal(lastPage(25, 25), 1);
  assert.equal(lastPage(0, 25), 1);
});

const people = [
  { name: 'b', age: 30 },
  { name: 'a', age: null },
  { name: 'c', age: 20 },
  { name: 'd', age: 30 },
  { name: 'e' },
  { name: 'f', age: '' },
];
const peopleColumns = [
  { field: 'name', header: 'Name' },
  { field: 'age', header: 'Age', type: 'number' as const },
];
const names = (sort: Query['sort']) =>
  runQuery(people, peopleColumns, { search: '', filters: [], sort, page: 1, pageSize: 25 })
    .rows.map((row) => (row as { name: string }).name)
    .join('');

test('rows sort by a column, equal ones in the original order and empty values last, in both directions', () => {
  assert.equal(names([{ field: 'age', direction: 'ascending' }]), 'cbdaef');
  assert.equal(names([{ field: 'age', direction: 'descending' }]), 'bdcaef');
});

test('a later sorted column decides only between rows equal in the earlier ones', () => {
  const age = { field: 'age', direction: 'descending' } as const;

  assert.equal(names([age, { field: 'name', direction: 'descending' }]), 'dbcfea');
  assert.equal(names([{ field: 'name', direction: 'ascending' }, age]), 'abcdef');
});

/** The values of one column, as they come out sorted. */
function sorted(type: 'text' | 'number' | 'date' | 'status', values: unknown[], direction: 'ascending' | 'descending' = 'ascending') {
  const column = { field: 'value', header: 'Value', type, choices: [{ value: 'New' }, { value: 'Packed' }, { value: 'Shipped' }] };
  const rows = values.map((value) => ({ value }));
  const query = { search: '', filters: [], sort: [{ field: 'value', direction }], page: 1, pageSize: 25 };
  return runQuery(rows, [column], query).rows.map((row) => (row as { value: unknown }).value);
}

test('text sorts as in English, ignoring case, with Å at A and Ö and Ø at O', () => {
  assert.deepEqual(sorted('text', ['Zed', 'Østby', 'bergen', 'Åsgård', 'Odd', 'Berg', 'Öberg', 'Asp', 'Oz']), [
    'Åsgård', 'Asp', 'Berg', 'bergen', 'Öberg', 'Odd', 'Østby', 'Oz', 'Zed',
  ]);
  // Only case apart: equal, so the original order.
  assert.deepEqual(sorted('text', ['b', 'BERG', 'berg', 'Berg']), ['b', 'BERG', 'berg', 'Berg']);
  assert.deepEqual(sorted('text', ['BERG', 'berg', 'a'], 'descending'), ['BERG', 'berg', 'a']);
});

test('status sorts in the order of its Choices, with other values after them', () => {
  assert.deepEqual(sorted('status', ['Shipped', 'Lost', 'New', null, 'Held', 'Packed']), [
    'New', 'Packed', 'Shipped', 'Held', 'Lost', null,
  ]);
  assert.deepEqual(sorted('status', ['Shipped', 'Lost', null, 'New'], 'descending'), ['Lost', 'Shipped', 'New', null]);
});

test('numbers and dates sort by value', () => {
  assert.deepEqual(sorted('number', [100, 9, -2, 10.5, 0]), [-2, 0, 9, 10.5, 100]);
  // A time of day is ignored.
  assert.deepEqual(sorted('date', ['2026-10-02', '2025-12-31', '2026-02-01T23:00', '2026-02-01T01:00']), [
    '2025-12-31', '2026-02-01T23:00', '2026-02-01T01:00', '2026-10-02',
  ]);
});

test('with all rows on one page, the page holds every row', () => {
  assert.deepEqual(runQuery(rows, columns, { search: '', filters: [], sort: [], page: 1, pageSize: 'all' }), { rows, total: 30 });
  assert.equal(lastPage(10_000, 'all'), 1);
  assert.equal(lastPage(0, 'all'), 1);
});

const companies = [
  { name: 'Berg Books', city: 'Oslo', code: 7001, seen: '2026-07-18', state: 'New' },
  { name: 'Östberg', city: 'Bergen', code: 2, seen: null, state: 'Shipped' },
  { name: 'Fish & Chips', city: null, code: 3, seen: '2025-01-01', state: 'New' },
];
const companyColumns = [
  { field: 'name', header: 'Name' },
  { field: 'city', header: 'City', type: 'text' as const },
  { field: 'code', header: 'Code', type: 'number' as const },
  { field: 'seen', header: 'Seen', type: 'date' as const },
  { field: 'state', header: 'State', type: 'status' as const, choices: [{ value: 'New' }, { value: 'Shipped' }] },
];
const found = (search: string) =>
  runQuery(companies, companyColumns, { search, filters: [], sort: [], page: 1, pageSize: 25 })
    .rows.map((row) => (row as { name: string }).name);

test('search keeps the rows with the text anywhere in a value of a text column, ignoring only case', () => {
  assert.deepEqual(found('BERG'), ['Berg Books', 'Östberg']);
  assert.deepEqual(found('rgen'), ['Östberg']);
  assert.deepEqual(found('östB'), ['Östberg']);
  // Accents matter, and words are not split or joined across values.
  assert.deepEqual(found('ostberg'), []);
  assert.deepEqual(found('books berg'), []);
  assert.deepEqual(found('books oslo'), []);
  // Signs mean only themselves.
  assert.deepEqual(found('h & c'), ['Fish & Chips']);
  assert.deepEqual(found('.'), []);
});

test('search looks in no number, date or status column, and finds no Empty value', () => {
  for (const text of ['7001', '2026', 'new', 'null']) assert.deepEqual(found(text), [], text);
});

test('spaces at the ends of the search are removed, and nothing left keeps every row', () => {
  assert.deepEqual(found('  oslo '), ['Berg Books']);
  assert.deepEqual(found('   '), ['Berg Books', 'Östberg', 'Fish & Chips']);
});

const boxes = [
  { id: 'B1', shipments: [] },
  { id: 'B2', shipments: [{ carrier: 'PostNord', note: 'urgent', weight: 77, items: [{ product: 'Desk lamp' }] }] },
  { id: 'B3', shipments: [{ carrier: 'Posten', items: null }, { carrier: 'DHL', items: [{ product: 'Notebook' }] }] },
  { id: 'B4' },
];
const boxNested = {
  field: 'shipments',
  columns: [
    { field: 'carrier', header: 'Carrier' },
    { field: 'weight', header: 'Weight', type: 'number' as const },
  ],
  nested: { field: 'items', columns: [{ field: 'product', header: 'Product' }] },
};

test('search looks in the text columns of the rows nested at both levels, and keeps the whole row', () => {
  const search = (text: string) =>
    runQuery(boxes, [{ field: 'id', header: 'Id' }], { search: text, filters: [], sort: [], page: 1, pageSize: 25 }, boxNested);

  assert.deepEqual(search('nord'), { rows: [boxes[1]], total: 1 });
  assert.deepEqual(search('NOTE'), { rows: [boxes[2]], total: 1 });
  assert.deepEqual(search('post').rows, [boxes[1], boxes[2]]);
  assert.deepEqual(search('b4').rows, [boxes[3]]);
  // A number column, and a field that no column shows.
  assert.equal(search('77').total, 0);
  assert.equal(search('urgent').total, 0);
  // Values of different rows are not one value.
  assert.equal(search('Posten DHL').total, 0);
});

test('search, sort order and paging work together, and the total is the number of matches', () => {
  const sort = [{ field: 'id', direction: 'descending' as const }];
  const page = runQuery(boxes, [{ field: 'id', header: 'Id' }], { search: 'post', filters: [], sort, page: 2, pageSize: 1 }, boxNested);

  assert.deepEqual(page, { rows: [boxes[1]], total: 2 });
});

const filtered = (filters: Query['filters'], search = '') =>
  runQuery(companies, companyColumns, { search, filters, sort: [], page: 1, pageSize: 25 })
    .rows.map((row) => (row as { name: string }).name);

test('a text filter keeps the rows with the text in that column, by the rule of the search', () => {
  assert.deepEqual(filtered([{ field: 'name', text: 'BERG' }]), ['Berg Books', 'Östberg']);
  assert.deepEqual(filtered([{ field: 'city', text: ' berg ' }]), ['Östberg']);
  assert.deepEqual(filtered([{ field: 'name', text: 'ostberg' }]), []);
  assert.deepEqual(filtered([{ field: 'name', text: '.' }]), []);
  // An Empty value matches no filter.
  assert.deepEqual(filtered([{ field: 'city', text: 'n' }]), ['Östberg']);
  assert.deepEqual(filtered([{ field: 'name', text: '  ' }]), ['Berg Books', 'Östberg', 'Fish & Chips']);
});

test('a filter with Choices keeps the rows whose value is one of those chosen', () => {
  assert.deepEqual(filtered([{ field: 'state', values: ['Shipped'] }]), ['Östberg']);
  assert.deepEqual(filtered([{ field: 'state', values: ['New', 'Shipped'] }]), ['Berg Books', 'Östberg', 'Fish & Chips']);
  // The value itself, not a part of it, and with its case.
  assert.deepEqual(filtered([{ field: 'state', values: ['new', 'Ship'] }]), []);
  // Nothing chosen means no filter.
  assert.deepEqual(filtered([{ field: 'state', values: [] }]), ['Berg Books', 'Östberg', 'Fish & Chips']);
});

test('the search and the filters of several columns must all match, and the total counts what does', () => {
  const state = { field: 'state', values: ['New'] };
  assert.deepEqual(filtered([{ field: 'name', text: 'berg' }, state]), ['Berg Books']);
  assert.deepEqual(filtered([state], 'fish'), ['Fish & Chips']);
  assert.deepEqual(filtered([{ field: 'name', text: 'berg' }, state], 'fish'), []);
  // A column the table does not have is passed over.
  assert.deepEqual(filtered([{ field: 'nothing', text: 'x' }, state]), ['Berg Books', 'Fish & Chips']);

  const query = { search: '', filters: [state], sort: [], page: 2, pageSize: 1 };
  assert.deepEqual(runQuery(companies, companyColumns, query), { rows: [companies[2]], total: 2 });
});

test('a range of numbers includes both its ends, and either end may be left out', () => {
  assert.deepEqual(filtered([{ field: 'code', from: 3, to: 7001 }]), ['Berg Books', 'Fish & Chips']);
  assert.deepEqual(filtered([{ field: 'code', from: 4 }]), ['Berg Books']);
  assert.deepEqual(filtered([{ field: 'code', to: 3 }]), ['Östberg', 'Fish & Chips']);
  assert.deepEqual(filtered([{ field: 'code', from: 7001, to: 2 }]), []);
});

test('a range of dates works the same way, on the calendar date alone', () => {
  assert.deepEqual(filtered([{ field: 'seen', from: '2025-01-01', to: '2026-07-18' }]), ['Berg Books', 'Fish & Chips']);
  assert.deepEqual(filtered([{ field: 'seen', from: '2025-01-02' }]), ['Berg Books']);
  assert.deepEqual(filtered([{ field: 'seen', to: '2026-07-17' }]), ['Fish & Chips']);
  assert.deepEqual(filtered([{ field: 'seen', from: '2026-07-19', to: '2025-01-01' }]), []);
  // A time of day is ignored, at the ends and in the rows.
  const rows = [{ at: '2026-07-18T23:59:00+02:00' }, { at: 'soon' }, { at: '' }, {}];
  const query = { search: '', filters: [{ field: 'at', from: '2026-07-18', to: '2026-07-18T00:00' }], sort: [], page: 1, pageSize: 25 };
  assert.deepEqual(runQuery(rows, [{ field: 'at', header: 'At', type: 'date' }], query).rows, [rows[0]]);
});

test('an Empty value never matches a range', () => {
  const rows = [{ n: null }, { n: '' }, {}, { n: 0 }];
  const columns = [{ field: 'n', header: 'N', type: 'number' as const }];
  const query = { search: '', filters: [{ field: 'n', to: 10 }], sort: [], page: 1, pageSize: 25 };
  assert.deepEqual(runQuery(rows, columns, query).rows, [rows[3]]);
});
