// The demo server's rules where the orders of the demos cannot show them: a second copy of the built server, with
// orders of its own, must answer as the query logic does.
import { expect, test, type APIRequestContext } from '@playwright/test';
import { spawn, type ChildProcess } from 'node:child_process';
import { once } from 'node:events';
import { cpSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { createServer, type AddressInfo } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { columns, nested } from '../../demo/web/columns.js';
import { runQuery, type Query } from '../../packages/element/src/query.ts';

const order = (id: string, values: { customer?: string; ordered?: string } = {}) => ({
  id,
  customer: 'Customer',
  country: 'Norway',
  status: 'New',
  ordered: '2026-01-01',
  delivered: null,
  total: 1,
  shipments: [],
  ...values,
});

const orders = [
  // A time of day is no part of a date.
  order('late', { ordered: '2026-01-05T23:00' }),
  order('early', { ordered: '2026-01-05T01:00' }),
  order('day', { ordered: '2026-01-05' }),
  // Text order takes neither width nor kind of kana for a difference.
  order('katakana', { customer: 'カ' }),
  order('wide', { customer: 'Ａ' }),
  order('hiragana', { customer: 'か' }),
  order('plain', { customer: 'A' }),
  order('half-width', { customer: 'ｶ' }),
  order('small', { customer: 'a' }),
  // Case is all that is ignored, as Unicode folds it, which also covers some signs that look like letters.
  order('long-s', { customer: 'ſport' }),
  order('s', { customer: 'Sport' }),
  order('kelvin', { customer: '\u212Aeller' }),
  order('k', { customer: 'Keller' }),
  order('sharp-s', { customer: 'Straße' }),
  order('capital-sharp-s', { customer: 'STRAẞE' }),
  order('angstrom', { customer: '\u212Bngström' }),
  order('a-ring', { customer: '\u00C5ngström' }),
  order('ohm', { customer: '\u2126' }),
  order('omega', { customer: '\u03A9' }),
  order('long-s-t', { customer: '\uFB05' }),
  order('s-t', { customer: '\uFB06' }),
  order('oxia', { customer: '\u1FD3 \u1FE3' }),
  order('tonos', { customer: '\u0390 \u03B0' }),
];

/** Typed text, and the two orders it finds. */
const FOUND: [string, string, string][] = [
  ['sport', 'long-s', 's'],
  ['ſport', 'long-s', 's'],
  ['keller', 'kelvin', 'k'],
  ['\u212Aeller', 'kelvin', 'k'],
  ['straße', 'sharp-s', 'capital-sharp-s'],
  ['ẞ', 'sharp-s', 'capital-sharp-s'],
  ['\u00E5ng', 'angstrom', 'a-ring'],
  ['\u212Bng', 'angstrom', 'a-ring'],
  ['\u03C9', 'ohm', 'omega'],
  ['\uFB05', 'long-s-t', 's-t'],
  ['\u0390', 'oxia', 'tonos'],
  ['\u1FE3', 'oxia', 'tonos'],
];

const freePort = () =>
  new Promise<number>((resolve) => {
    const probe = createServer().listen(0, () => {
      const { port } = probe.address() as AddressInfo;
      probe.close(() => resolve(port));
    });
  });

let folder: string;
let server: ChildProcess;
let address: string;

test.beforeAll(async () => {
  folder = mkdtempSync(join(tmpdir(), 'data-table-server-'));
  cpSync('artifacts/demo', folder, { recursive: true });
  writeFileSync(join(folder, 'orders.json'), JSON.stringify(orders));
  const [port, other] = [await freePort(), await freePort()];
  address = `http://localhost:${port}`;
  // PORT is set on many machines, for something else. The demo does not take it for its own.
  server = spawn('dotnet', [join(folder, 'Demo.Server.dll')], {
    env: { ...process.env, PORT: String(other), DATA_TABLE_PORT: String(port) },
    stdio: 'ignore',
  });
  await expect.poll(() => fetch(`${address}/api/orders`).then((response) => response.ok, () => false)).toBe(true);
});

test.afterAll(async () => {
  if (server.exitCode === null) {
    server.kill();
    await once(server, 'exit');
  }
  rmSync(folder, { recursive: true, force: true });
});

/** The ids of the rows the server answers with, which must be those of the query logic. */
async function answer(request: APIRequestContext, part: Partial<Query>): Promise<string[]> {
  const query: Query = { search: '', filters: [], sort: [], page: 1, pageSize: 'all', ...part };
  const response = await request.post(`${address}/api/orders/query`, { data: query });
  expect(response.status()).toBe(200);
  const ids = (rows: readonly object[]) => rows.map((row) => (row as { id: string }).id);
  const { rows } = (await response.json()) as { rows: object[] };
  expect(ids(rows)).toEqual(ids(runQuery(orders, columns, query, nested).rows));
  return ids(rows);
}

test('dates are sorted by the day alone', async ({ request }) => {
  for (const direction of ['ascending', 'descending'] as const) {
    const ids = await answer(request, { sort: [{ field: 'ordered', direction }] });
    expect(ids.filter((id) => ['late', 'early', 'day'].includes(id))).toEqual(['late', 'early', 'day']);
  }
});

test('text that differs only in width or kind of kana sorts as equal', async ({ request }) => {
  const ids = await answer(request, { sort: [{ field: 'customer', direction: 'ascending' }] });

  // Rows that are equal keep the Original order.
  expect(ids.filter((id) => ['wide', 'plain', 'small'].includes(id))).toEqual(['wide', 'plain', 'small']);
  expect(ids.filter((id) => ['katakana', 'hiragana', 'half-width'].includes(id))).toEqual(['katakana', 'hiragana', 'half-width']);
  await answer(request, { sort: [{ field: 'customer', direction: 'descending' }] });
});

for (const [text, ...ids] of FOUND) {
  test(`the server finds what the browser finds for ${text}`, async ({ request }) => {
    expect(await answer(request, { search: text })).toEqual(ids);
    expect(await answer(request, { filters: [{ field: 'customer', text }] })).toEqual(ids);
  });
}
