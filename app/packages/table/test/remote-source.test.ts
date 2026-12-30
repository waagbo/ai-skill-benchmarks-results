import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { defaultQuery } from '../src/model/query.js';
import { createRemoteSource } from '../src/model/remote-source.js';
import type { DataSource, TableQuery } from '../src/types.js';

interface Call {
  query: TableQuery;
  signal: AbortSignal;
  resolve(reply: unknown): void;
  reject(error: Error): void;
}

function setup() {
  const calls: Call[] = [];
  const changed = vi.fn();
  const dataSource: DataSource = (query, { signal }) =>
    new Promise((resolve, reject) =>
      calls.push({ query, signal, resolve: resolve as Call['resolve'], reject }),
    );
  return { calls, changed, source: createRemoteSource(dataSource, changed) };
}

const query = (part: Partial<TableQuery> = {}): TableQuery => ({ ...defaultQuery(), ...part });
const reply = { rows: [{ id: 1 }], total: 30 };
const settle = () => vi.advanceTimersByTimeAsync(0);

beforeEach(() => vi.useFakeTimers());
afterEach(() => vi.useRealTimers());

describe('createRemoteSource', () => {
  test('asks once for a query, and is ready with the reply', async () => {
    const { calls, source, changed } = setup();
    source.load(query());
    source.load(query());

    expect(calls).toHaveLength(1);
    expect(source.state()).toEqual({ status: 'loading', rows: [], total: undefined });
    calls[0]?.resolve(reply);
    await settle();
    expect(source.state()).toEqual({ status: 'ready', rows: reply.rows, total: 30 });
    expect(changed).toHaveBeenCalledTimes(1);
  });

  test('shows only the reply to the latest query and aborts the others', async () => {
    const { calls, source } = setup();
    source.load(query());
    source.load(query({ search: 'a' }));
    calls[1]?.resolve({ rows: [], total: 0 });
    calls[0]?.resolve(reply);
    await settle();

    expect(calls[0]?.signal.aborted).toBe(true);
    expect(source.state()).toMatchObject({ status: 'ready', total: 0 });
  });

  test('keeps the total while turning pages and sorting, not after a new search or filter', async () => {
    const { calls, source } = setup();
    source.load(query());
    calls[0]?.resolve(reply);
    await settle();

    source.load(query({ page: 2, sort: [{ field: 'a', direction: 'ascending' }] }));
    expect(source.state()).toEqual({ status: 'loading', rows: [], total: 30 });
    source.load(query({ search: 'a' }));
    expect(source.state().total).toBeUndefined();
  });

  test.each([
    ['a failure', (call: Call) => call.reject(new Error('offline'))],
    ['a reply without rows', (call: Call) => call.resolve({ total: 3 })],
    ['a reply with a senseless total', (call: Call) => call.resolve({ rows: [], total: -1 })],
    ['rows that are not objects', (call: Call) => call.resolve({ rows: [null], total: 1 })],
    ['no reply at all', () => undefined],
  ])('is in error after %s', async (_name, answer) => {
    const { calls, source } = setup();
    source.load(query());
    answer(calls[0] as Call);
    await vi.advanceTimersByTimeAsync(15_000);

    expect(source.state()).toMatchObject({ status: 'error', rows: [] });
  });

  test('waits the whole 15 seconds, then gives up and aborts', async () => {
    const { calls, source } = setup();
    source.load(query());
    await vi.advanceTimersByTimeAsync(14_999);
    expect(source.state().status).toBe('loading');
    await vi.advanceTimersByTimeAsync(1);

    expect(source.state().status).toBe('error');
    expect(calls[0]?.signal.aborted).toBe(true);
    calls[0]?.resolve(reply);
    await settle();
    expect(source.state().status).toBe('error');
  });

  test('asks again for the current query on reload', async () => {
    const { calls, source } = setup();
    source.load(query({ page: 2 }));
    calls[0]?.reject(new Error('offline'));
    await settle();
    source.reload();

    expect(calls[1]?.query).toEqual(query({ page: 2 }));
    expect(source.state().status).toBe('loading');
  });

  test('is in error when the data source throws', async () => {
    const source = createRemoteSource(() => {
      throw new Error('broken');
    }, vi.fn());
    source.load(query());
    await settle();

    expect(source.state().status).toBe('error');
  });
});
