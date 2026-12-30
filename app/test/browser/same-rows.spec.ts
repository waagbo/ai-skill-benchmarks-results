// The query logic and the demo server, given the same queries, must give the same rows in the same order.
import { expect, test } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { columns, nested } from '../../demo/web/columns.js';
import { runQuery, type Query, type SortedColumn } from '../../packages/element/src/query.ts';
import type { Row } from '../../packages/element/src/types.ts';

// Written by the build.
const orders = JSON.parse(readFileSync('data/orders.json', 'utf8')) as Row[];

const up = (field: string): SortedColumn => ({ field, direction: 'ascending' });
const down = (field: string): SortedColumn => ({ field, direction: 'descending' });

/** Add the cases of each new part of a query here. */
const queries: Query[] = [
  { search: '', filters: [], sort: [], page: 1, pageSize: 25 },
  { search: '', filters: [], sort: [], page: 2, pageSize: 10 },
  { search: '', filters: [], sort: [], page: 7, pageSize: 50 },
  { search: '', filters: [], sort: [], page: 400, pageSize: 25 },
  { search: '', filters: [], sort: [], page: 100, pageSize: 100 },
  { search: '', filters: [], sort: [], page: 1, pageSize: 'all' },
  { search: '', filters: [], sort: [down('total'), up('customer')], page: 1, pageSize: 'all' },
  // Past the end.
  { search: '', filters: [], sort: [], page: 401, pageSize: 25 },
  { search: '', filters: [], sort: [up('customer')], page: 3, pageSize: 25 },
  { search: '', filters: [], sort: [down('total')], page: 400, pageSize: 25 },
  // A column the table does not have is passed over.
  { search: '', filters: [], sort: [up('nothing'), down('ordered')], page: 1, pageSize: 25 },
  // In an item, in a shipment, and in the order itself.
  { search: 'desk lamp', filters: [], sort: [], page: 1, pageSize: 25 },
  { search: 'POSTNORD', filters: [], sort: [], page: 2, pageSize: 10 },
  { search: '  berg bikes ', filters: [], sort: [down('total')], page: 1, pageSize: 'all' },
  { search: 'östberg', filters: [], sort: [up('customer')], page: 3, pageSize: 25 },
  // Past the end of the matches.
  { search: 'berg', filters: [], sort: [], page: 400, pageSize: 25 },
  // Accents matter; dates and statuses are not searched; signs mean only themselves.
  { search: 'ostberg', filters: [], sort: [], page: 1, pageSize: 25 },
  // Case is folded as Unicode does it: a long s is an s, and the Kelvin sign a k.
  { search: 'ſport', filters: [], sort: [], page: 1, pageSize: 25 },
  { search: '\u212Aeller', filters: [], sort: [], page: 1, pageSize: 25 },
  { search: '2026', filters: [], sort: [], page: 1, pageSize: 25 },
  { search: 'shipped', filters: [], sort: [], page: 1, pageSize: 25 },
  { search: '<b>&</b>', filters: [], sort: [], page: 1, pageSize: 10 },
  { search: '.', filters: [], sort: [], page: 1, pageSize: 25 },
  { search: '   ', filters: [], sort: [], page: 1, pageSize: 25 },
  // Text filters, one for each text column, then several together.
  { search: '', filters: [{ field: 'id', text: '-012' }], sort: [], page: 2, pageSize: 25 },
  { search: '', filters: [{ field: 'customer', text: ' BERG ' }], sort: [], page: 1, pageSize: 'all' },
  { search: '', filters: [{ field: 'country', text: 'land' }], sort: [down('total')], page: 3, pageSize: 50 },
  { search: '', filters: [{ field: 'customer', text: '<b>&</b>' }], sort: [], page: 1, pageSize: 10 },
  { search: '', filters: [{ field: 'customer', text: 'ostberg' }], sort: [], page: 1, pageSize: 25 },
  { search: '', filters: [{ field: 'customer', text: '   ' }], sort: [], page: 1, pageSize: 25 },
  // Choices.
  { search: '', filters: [{ field: 'status', values: ['Shipped', 'Delivered'] }], sort: [up('status')], page: 1, pageSize: 'all' },
  { search: '', filters: [{ field: 'status', values: ['shipped', 'Ship'] }], sort: [], page: 1, pageSize: 25 },
  { search: '', filters: [{ field: 'status', values: [] }], sort: [], page: 1, pageSize: 25 },
  // With the search, and a column the table does not have.
  {
    search: 'desk lamp',
    filters: [{ field: 'customer', text: 'berg' }, { field: 'status', values: ['Packed'] }],
    sort: [up('customer')],
    page: 1,
    pageSize: 25,
  },
  { search: '', filters: [{ field: 'nothing', text: 'x' }, { field: 'country', text: 'nor' }], sort: [], page: 1, pageSize: 25 },
  // Ranges of numbers: both ends, one, one value alone, a from above the to, and ends finer than the values.
  { search: '', filters: [{ field: 'total', from: 5000, to: 20000 }], sort: [down('total')], page: 2, pageSize: 25 },
  { search: '', filters: [{ field: 'total', from: 20000 }], sort: [], page: 1, pageSize: 'all' },
  { search: '', filters: [{ field: 'total', to: 888 }], sort: [], page: 1, pageSize: 'all' },
  { search: '', filters: [{ field: 'total', from: 888, to: 888 }], sort: [], page: 1, pageSize: 25 },
  { search: '', filters: [{ field: 'total', from: 888.001, to: 2404.4999 }], sort: [up('total')], page: 1, pageSize: 25 },
  { search: '', filters: [{ field: 'total', from: 20000, to: 5000 }], sort: [], page: 1, pageSize: 25 },
  { search: '', filters: [{ field: 'total', from: -1, to: 1e300 }], sort: [], page: 1, pageSize: 10 },
  { search: '', filters: [{ field: 'total', from: 1e300 }], sort: [], page: 1, pageSize: 25 },
  // Ranges of dates, one of them on a column with Empty values.
  { search: '', filters: [{ field: 'ordered', from: '2026-03-01', to: '2026-03-31' }], sort: [up('ordered')], page: 1, pageSize: 'all' },
  { search: '', filters: [{ field: 'ordered', from: '2026-07-18', to: '2026-07-18' }], sort: [], page: 1, pageSize: 25 },
  { search: '', filters: [{ field: 'delivered', from: '2026-12-01' }], sort: [down('delivered')], page: 1, pageSize: 'all' },
  { search: '', filters: [{ field: 'delivered', to: '2025-12-31T12:00' }], sort: [], page: 1, pageSize: 'all' },
  { search: '', filters: [{ field: 'delivered', from: '2026-05-01', to: '2026-04-01' }], sort: [], page: 1, pageSize: 25 },
  // The case of the images.
  {
    search: 'berg',
    filters: [{ field: 'status', values: ['Shipped', 'Delivered'] }, { field: 'total', from: 5000, to: 20000 }],
    sort: [down('total')],
    page: 1,
    pageSize: 25,
  },
];

for (const query of queries) {
  test(`the server answers ${JSON.stringify(query)} as the query logic does`, async ({ request }) => {
    const response = await request.post('/api/orders/query', { data: query });

    expect(response.status()).toBe(200);
    expect(await response.json()).toEqual(runQuery(orders, columns, query, nested));
  });
}

/** Compared with all orders on one page, by their ids. */
const sortOrders: SortedColumn[][] = [
  ...columns.flatMap((column) => [[up(column.field)], [down(column.field)]]),
  [up('status'), down('total')],
  [down('country'), up('customer'), down('delivered')],
  [up('delivered'), down('status'), down('id')],
];

for (const sort of sortOrders) {
  const name = sort.map(({ field, direction }) => `${field} ${direction}`).join(', ');
  test(`the server sorts all orders by ${name} as the query logic does`, async ({ request }) => {
    const query = { search: '', filters: [], sort, page: 1, pageSize: orders.length };
    const response = await request.post('/api/orders/query', { data: query });

    const ids = (rows: readonly Row[]) => rows.map((row) => (row as { id: string }).id);
    expect(ids(((await response.json()) as { rows: Row[] }).rows)).toEqual(ids(runQuery(orders, columns, query).rows));
  });
}

test('the server refuses a query it cannot answer', async ({ request }) => {
  const sideways = { page: 1, pageSize: 25, sort: [{ field: 'id', direction: 'sideways' }] };
  const refused = [{ page: 0, pageSize: 25 }, { page: 1, pageSize: 0 }, { page: 1, pageSize: 'some' }, { page: 1 }, {}, sideways];
  for (const query of refused) {
    expect((await request.post('/api/orders/query', { data: query })).status()).toBe(400);
  }
});
