// Where the rows come from: the Browser source works on rows it is given, and the Server source asks the application's
// function for one page at a time (ADR 0001). The element has one of each and reads the one in use the same way.
import { runQuery, withinPages, type LoadRows, type Page, type Query } from './query.ts';
import type { Column, NestedTable, Row } from './types.ts';

export interface Source {
  /** The page of the user's choices, or why there is none. */
  current(): Page | 'loading' | 'error';
  /** How many rows match, when that is known even without the page. */
  knownTotal(): number | undefined;
  /** The choices have changed: gets their rows and draws. Where that takes asking, it waits `pause` milliseconds. */
  refresh(pause?: number): void;
  /** What was worked out before may no longer hold. */
  forget(): void;
  /** Gives up what is under way, as the other source takes over. */
  stop(): void;
  /** The user wants to try again after an error. */
  retry(): void;
  /** The rows to make the columns wide enough for, if there are any. */
  widthRows(page: Page | undefined): readonly Row[] | undefined;
  /** The first of those rows decide the column widths for good, and what is longer in later ones wraps. */
  readonly settlesWidths: boolean;
}

/** What a source needs from the table. */
export interface SourceOptions {
  /** The user's choices. */
  query(): Query;
  /** The rows have become fewer than the page the user is on: this is the query for the last page there is. */
  move(query: Query): void;
  draw(): void;
}

export interface BrowserSource extends Source {
  /** All rows. Undefined while they are on their way. */
  rows: readonly Row[] | undefined;
  /** The application could not fetch them. */
  error: boolean;
}

export function createBrowserSource(
  options: SourceOptions & {
    columns(): readonly Column[];
    nested(): NestedTable | undefined;
    /** Only the application can try again. */
    retry(): void;
  },
): BrowserSource {
  const source: BrowserSource = {
    rows: undefined,
    error: false,
    settlesWidths: false,
    current() {
      const { rows, error } = source;
      if (error) return 'error';
      if (!rows) return 'loading';
      const run = (query: Query) => runQuery(rows, options.columns(), query, options.nested());
      const query = options.query();
      const page = run(query);
      const within = withinPages(query, page.total);
      if (within === query) return page;
      options.move(within);
      return run(within);
    },
    // The page has it, and is there whenever the rows are.
    knownTotal: () => undefined,
    refresh: () => options.draw(),
    forget: () => {},
    stop: () => {},
    retry: () => options.retry(),
    widthRows: () => source.rows,
  };
  return source;
}

export interface ServerSource extends Source {
  /** The application's function. Another one is used from the next request on. */
  loadRows: LoadRows | undefined;
}

/** What decides how many rows match: all of a query but the sort order and the page. */
const matchKey = (query: Query): string =>
  JSON.stringify({ ...query, sort: undefined, page: undefined, pageSize: undefined });

export function createServerSource(options: SourceOptions): ServerSource {
  // The latest request, what has come of it, and the last total with the key of the choices it is true for.
  let request: AbortController | undefined;
  let reply: Page | 'loading' | 'error' = 'loading';
  let known: { matchKey: string; total: number } | undefined;

  async function ask(loadRows: LoadRows, signal: AbortSignal): Promise<void> {
    const query = options.query();
    let answer: Page | 'error';
    try {
      answer = await loadRows({ ...query }, signal);
    } catch {
      answer = 'error';
    }
    // Only the reply to the latest request is used.
    if (signal.aborted) return;
    // Answered, so there is nothing left to abort.
    request = undefined;
    reply = answer;
    if (answer !== 'error') {
      known = { matchKey: matchKey(query), total: answer.total };
      const within = withinPages(query, answer.total);
      if (within !== query) {
        options.move(within);
        return source.refresh();
      }
    }
    options.draw();
  }

  const source: ServerSource = {
    loadRows: undefined,
    settlesWidths: true,
    current: () => reply,
    knownTotal: () => (known?.matchKey === matchKey(options.query()) ? known.total : undefined),
    refresh(pause = 0) {
      request?.abort();
      const loadRows = source.loadRows!;
      const { signal } = (request = new AbortController());
      reply = 'loading';
      options.draw();
      const send = () => void (signal.aborted || ask(loadRows, signal));
      if (pause) setTimeout(send, pause);
      else send();
    },
    forget: () => void (known = undefined),
    stop: () => request?.abort(),
    retry: () => source.refresh(),
    widthRows: (page) => page?.rows,
  };
  return source;
}
