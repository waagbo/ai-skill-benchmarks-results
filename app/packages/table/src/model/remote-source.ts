import type { DataSource, Row, TableQuery } from '../types.js';

const TIMEOUT = 15_000;

export interface RemoteState {
  status: 'loading' | 'ready' | 'error';
  rows: readonly Row[];
  /** Undefined while it is not known for the current search and filters. */
  total: number | undefined;
}

/** Asks a data source for one page at a time. Only the reply to the latest question counts. */
export function createRemoteSource(dataSource: DataSource, changed: () => void) {
  let current: TableQuery | undefined;
  let state: RemoteState = { status: 'loading', rows: [], total: undefined };
  let request: AbortController | undefined;

  async function ask(query: TableQuery): Promise<void> {
    request?.abort();
    const mine = (request = new AbortController());
    let timer: ReturnType<typeof setTimeout> | undefined;
    const late = new Promise<never>((_, reject) => {
      timer = setTimeout(() => {
        reject(new Error('No reply'));
        mine.abort();
      }, TIMEOUT);
    });
    try {
      // The function gets its own copy of the query.
      const reply = await Promise.race([dataSource(structuredClone(query), { signal: mine.signal }), late]);
      if (mine !== request) return;
      state = { status: 'ready', ...check(reply) };
    } catch {
      if (mine !== request) return;
      state = { status: 'error', rows: [], total: state.total };
    } finally {
      clearTimeout(timer);
    }
    changed();
  }

  return {
    state: () => state,
    /** Asks for the query, unless it is the one already asked for. */
    load(query: TableQuery): void {
      if (current && JSON.stringify(current) === JSON.stringify(query)) return;
      const sameMatches =
        current !== undefined &&
        current.search === query.search &&
        JSON.stringify(current.filters) === JSON.stringify(query.filters);
      current = query;
      state = { status: 'loading', rows: [], total: sameMatches ? state.total : undefined };
      void ask(query);
    },
    reload(): void {
      if (!current) return;
      state = { status: 'loading', rows: [], total: state.total };
      void ask(current);
    },
    /** Stops waiting, when the source is no longer used. */
    dispose(): void {
      request?.abort();
      request = undefined;
    },
  };
}

function check(reply: unknown): { rows: readonly Row[]; total: number } {
  const { rows, total } = (reply ?? {}) as { rows?: unknown; total?: unknown };
  const isRow = (row: unknown) => typeof row === 'object' && row !== null;
  if (!Array.isArray(rows) || !rows.every(isRow) || !Number.isInteger(total) || (total as number) < 0) {
    throw new Error('Unreadable reply');
  }
  return { rows: rows as Row[], total: total as number };
}
