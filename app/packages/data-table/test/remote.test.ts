import { test, mock } from 'node:test';
import assert from 'node:assert/strict';
import { RemoteRows } from '../src/remote.ts';
import type { Page, View } from '../src/types.ts';

const view = (change: Partial<View> = {}): View => ({ search: '', filters: {}, sort: [], page: 1, pageSize: 25, ...change });
const settle = () => new Promise(done => setImmediate(done));

/** A server whose answers the test gives by hand. */
function server() {
  const calls: { query: View; signal: AbortSignal; answer(page: unknown): void; fail(): void }[] = [];
  const load = (query: View, { signal }: { signal: AbortSignal }) =>
    new Promise<Page>((resolve, reject) => {
      calls.push({ query, signal, answer: resolve as (p: unknown) => void, fail: () => reject(new Error('down')) });
    });
  let changes = 0;
  const remote = new RemoteRows(load, () => changes++);
  return { calls, remote, changes: () => changes };
}

test('asks for the view and then has its rows and total', async () => {
  const { calls, remote } = server();
  remote.request(view(), false);
  assert.equal(remote.status, 'loading');
  assert.deepEqual(calls[0]!.query, view());
  calls[0]!.answer({ rows: [{ id: 1 }], total: 60 });
  await settle();
  assert.equal(remote.status, 'ready');
  assert.deepEqual(remote.rows, [{ id: 1 }]);
  assert.equal(remote.totalFor(view()), 60);
});

test('the same view is not asked for twice', () => {
  const { calls, remote } = server();
  remote.request(view(), false);
  remote.request(view(), false);
  assert.equal(calls.length, 1);
});

test('a new view drops the rows of the old one, and a late answer never replaces a newer one', async () => {
  const { calls, remote } = server();
  remote.request(view(), false);
  remote.request(view({ search: 'a' }), false);
  assert.ok(calls[0]!.signal.aborted);
  calls[1]!.answer({ rows: [{ id: 'new' }], total: 1 });
  calls[0]!.answer({ rows: [{ id: 'old' }], total: 9 });
  await settle();
  assert.deepEqual(remote.rows, [{ id: 'new' }]);
  remote.request(view({ search: 'a', page: 2 }), false);
  assert.equal(remote.rows, undefined);
});

test('the total counts only for the search and filters that it was for', async () => {
  const { calls, remote } = server();
  remote.request(view(), false);
  calls[0]!.answer({ rows: [], total: 60 });
  await settle();
  assert.equal(remote.totalFor(view({ page: 2, sort: [{ field: 'a', direction: 'asc' }] })), 60);
  assert.equal(remote.totalFor(view({ search: 'x' })), undefined);
  assert.equal(remote.totalFor(view({ filters: { a: { text: 'x' } } })), undefined);
});

for (const [name, spoil] of [
  ['a failed connection or an error from the server', (call: { fail(): void }) => call.fail()],
  ['an answer that is not a page', (call: { answer(p: unknown): void }) => call.answer({ rows: 'no' })],
] as const) {
  test(`${name} is an error, and only a retry asks again`, async () => {
    const { calls, remote } = server();
    remote.request(view(), false);
    spoil(calls[0]!);
    await settle();
    assert.equal(remote.status, 'error');
    remote.request(view(), false);
    assert.equal(calls.length, 1);
    remote.retry();
    assert.equal(remote.status, 'loading');
    calls[1]!.answer({ rows: [], total: 0 });
    await settle();
    assert.equal(remote.status, 'ready');
  });
}

test('a loader that throws is an error too', async () => {
  const remote = new RemoteRows(() => {
    throw new Error('broken');
  }, () => {});
  remote.request(view(), false);
  await settle();
  assert.equal(remote.status, 'error');
});

test('no answer within 10 seconds is an error, and the request is given up', async t => {
  t.mock.timers.enable({ apis: ['setTimeout'] });
  const { calls, remote, changes } = server();
  remote.request(view(), false);
  t.mock.timers.tick(9_999);
  assert.equal(remote.status, 'loading');
  t.mock.timers.tick(1);
  assert.equal(remote.status, 'error');
  assert.ok(calls[0]!.signal.aborted);
  assert.equal(changes(), 1);
  calls[0]!.answer({ rows: [], total: 0 });
  await settle();
  assert.equal(remote.status, 'error');
  mock.timers.reset();
});

test('typing sends one request, when the typing pauses', t => {
  t.mock.timers.enable({ apis: ['setTimeout'] });
  const { calls, remote } = server();
  remote.request(view({ search: 'l' }), true);
  t.mock.timers.tick(100);
  remote.request(view({ search: 'la' }), true);
  assert.equal(remote.status, 'loading');
  t.mock.timers.tick(200);
  assert.deepEqual(calls.map(c => c.query.search), ['la']);
});

test('a disposed loader changes nothing any more', async () => {
  const { calls, remote, changes } = server();
  remote.request(view(), false);
  remote.dispose();
  calls[0]!.answer({ rows: [], total: 0 });
  await settle();
  assert.ok(calls[0]!.signal.aborted);
  assert.equal(changes(), 0);
});
