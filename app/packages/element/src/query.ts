// The query logic: rows, columns and a query in, one page and the total out. No DOM.
import type { Column, NestedTable, Row } from './types.ts';
import { dayOf, isEmpty, valueOf } from './values.ts';

/** One column of the Sort order. */
export interface SortedColumn {
  field: string;
  direction: 'ascending' | 'descending';
}

/** The condition of an Active filter. Which of these it has follows the column's type. */
export interface Filter {
  field: string;
  /** For a text column: the value contains this. Without spaces at its ends. */
  text?: string;
  /** For a status column: the value is one of these Choices, in their order. */
  values?: readonly string[];
  /** The lower end of a range, included: a number for a number column, year-month-day for a date column. */
  from?: number | string;
  /** The upper end, included, written as `from`. One end may be left out. */
  to?: number | string;
}

export interface Query {
  /** The Search text, without spaces at its ends. Empty when there is none. */
  search: string;
  /** One for each Active filter, in the order of the columns. A row has to match all of them. */
  filters: readonly Filter[];
  /** The Sort order, the first column first. Empty for the Original order. */
  sort: readonly SortedColumn[];
  /** Counted from 1. */
  page: number;
  pageSize: PageSize;
}

export type PageSize = number | 'all';

export interface Page {
  rows: readonly Row[];
  total: number;
}

/** `nested` describes the Nested tables, which the Search looks in too. */
export function runQuery(rows: readonly Row[], columns: readonly Column[], query: Query, nested?: NestedTable): Page {
  const matches = searchRows(filterRows(rows, columns, query.filters), columns, nested, query.search);
  const sorted = sortRows(matches, columns, query.sort);
  const { pageSize } = query;
  if (pageSize === 'all') return { rows: sorted, total: matches.length };
  const start = (query.page - 1) * pageSize;
  return { rows: sorted.slice(start, start + pageSize), total: matches.length };
}

/**
 * The rows that hold the text within a single value of a text column, their own or that of a row nested under them.
 * Spaces at the ends of the text are removed and only case is ignored.
 * The demo server has the same rules (demo/server/Orders.cs).
 */
function searchRows(
  rows: readonly Row[],
  columns: readonly Column[],
  nested: NestedTable | undefined,
  search: string,
): readonly Row[] {
  const text = search.trim();
  return text ? rows.filter(holding(containing(text), columns, nested)) : rows;
}

/** Tells whether a value contains the text, ignoring only case. An Empty value contains nothing. */
function containing(text: string): (value: unknown) => boolean {
  // Unlike lowering the case of both, this compares character by character, as the server does.
  const pattern = new RegExp(text.replace(/[\\^$.*+?()[\]{}|]/g, '\\$&'), 'iu');
  return (value) => !isEmpty(value) && pattern.test(String(value));
}

/** Tells whether a row of a table with these columns and Nested tables has a text that `matches`. */
function holding(
  matches: (value: unknown) => boolean,
  columns: readonly Column[],
  nested: NestedTable | undefined,
): (row: Row) => boolean {
  const fields = columns.filter(({ type = 'text' }) => type === 'text').map(({ field }) => field);
  const below = nested && holding(matches, nested.columns, nested.nested);
  return (row) => {
    const own = fields.some((field) => matches(valueOf(row, field)));
    if (own || !below) return own;
    const under = valueOf(row, nested.field);
    return Array.isArray(under) && under.some(below);
  };
}

/**
 * The rows that match every filter on its column. An Empty value matches none.
 * The demo server has the same rules (demo/server/Orders.cs).
 */
function filterRows(rows: readonly Row[], columns: readonly Column[], filters: readonly Filter[]): readonly Row[] {
  const conditions = filters.flatMap((filter) => {
    const column = columns.find((column) => column.field === filter.field);
    const matches = column && condition(column, filter);
    return matches ? [{ field: filter.field, matches }] : [];
  });
  if (!conditions.length) return rows;
  return rows.filter((row) => conditions.every(({ field, matches }) => matches(valueOf(row, field))));
}

/** What a filter asks of a value in its column. Nothing when it asks nothing. */
function condition(column: Column, filter: Filter): ((value: unknown) => boolean) | undefined {
  switch (column.type ?? 'text') {
    case 'text': {
      const text = filter.text?.trim();
      return text ? containing(text) : undefined;
    }
    case 'status': {
      const chosen = new Set(filter.values);
      return chosen.size ? (value) => !isEmpty(value) && chosen.has(String(value)) : undefined;
    }
    case 'number':
      return within(numberOf, filter);
    case 'date':
      return within(dayOf, filter);
    default:
      return undefined;
  }
}

const numberOf = (value: unknown) => (isEmpty(value) || Number.isNaN(Number(value)) ? undefined : Number(value));

/** A range: both ends included, either may be left out. `read` gives nothing for what has no place in it. */
function within<T extends number | string>(
  read: (value: unknown) => T | undefined,
  filter: Filter,
): ((value: unknown) => boolean) | undefined {
  const from = read(filter.from);
  const to = read(filter.to);
  if (from === undefined && to === undefined) return undefined;
  return (value) => {
    const at = read(value);
    return at !== undefined && (from === undefined || at >= from) && (to === undefined || at <= to);
  };
}

/**
 * The rows in the Sort order. Rows equal in every sorted column keep their order, and Empty values come last,
 * in both directions. The demo server has the same rules (demo/server/Orders.cs).
 */
export function sortRows(rows: readonly Row[], columns: readonly Column[], sort: readonly SortedColumn[]): readonly Row[] {
  const keys = sort.flatMap(({ field, direction }) => {
    const column = columns.find((column) => column.field === field);
    return column ? [{ field, compare: comparison(column), sign: direction === 'descending' ? -1 : 1 }] : [];
  });
  if (!keys.length) return rows;
  // The built-in sort is stable, so turning a comparison round leaves equal rows as they were.
  return [...rows].sort((a, b) => {
    for (const { field, compare, sign } of keys) {
      const x = valueOf(a, field);
      const y = valueOf(b, field);
      if (isEmpty(x) || isEmpty(y)) {
        if (isEmpty(x) !== isEmpty(y)) return isEmpty(x) ? 1 : -1;
        continue;
      }
      const order = compare(x, y);
      if (order) return order * sign;
    }
    return 0;
  });
}

/** Text order (ADR 0002): as in English and ignoring case. */
const textOrder = new Intl.Collator('en', { sensitivity: 'accent' }).compare;

/** How two values of a column compare, ascending. Neither is an Empty value. */
function comparison(column: Column): (a: unknown, b: unknown) => number {
  switch (column.type) {
    case 'number': {
      // What is not a number comes after the numbers.
      const number = (value: unknown) => (Number.isNaN(Number(value)) ? Infinity : Number(value));
      return (a, b) => number(a) - number(b) || 0;
    }
    case 'date': {
      // Year-month-day sorts as it is written, and so does what is not a date.
      const day = (value: unknown) => dayOf(value) ?? String(value);
      return (a, b) => (day(a) < day(b) ? -1 : day(a) > day(b) ? 1 : 0);
    }
    case 'status': {
      const choices = column.choices ?? [];
      const places = new Map(choices.map((choice, place) => [choice.value, place]));
      // Values that are not Choices come after them, in Text order.
      const place = (value: unknown) => places.get(String(value)) ?? choices.length;
      return (a, b) => place(a) - place(b) || textOrder(String(a), String(b));
    }
    default:
      return (a, b) => textOrder(String(a), String(b));
  }
}

/** A Server source: the application's function that fetches one page and the total. */
export type LoadRows = (query: Query, signal: AbortSignal) => Promise<Page>;

/** The number of the page that holds the last row. Without rows there is still one page. */
export function lastPage(total: number, pageSize: PageSize): number {
  return pageSize === 'all' ? 1 : Math.max(1, Math.ceil(total / pageSize));
}

/** The query itself, or, when its page is past the last one there is, the query for that one. */
export function withinPages(query: Query, total: number): Query {
  const last = lastPage(total, query.pageSize);
  return query.page > last ? { ...query, page: last } : query;
}

/** The number, counted from 1, that the first row of the query's page has among all matching rows. */
export function firstNumber({ page, pageSize }: Query): number {
  return pageSize === 'all' ? 1 : (page - 1) * pageSize + 1;
}
