// Search, filtering and sorting of rows in the browser. The demo server does the same in C#
// (OrderQuery.cs), and tests/shared/query-cases.json holds both to the same rows and order.
import { day, number } from './format.ts';
import { lower, sortKey } from './text.ts';
import type { Column, Filter, NestedTable, SortColumn, View } from './types.ts';

type Key = string | number | null;

export function value(row: object, field: string): unknown {
  return (row as Record<string, unknown>)[field];
}

/** The rows of a list, without the places that hold none. */
export function rowsOf(list: unknown): object[] {
  return Array.isArray(list) ? list.filter(row => row !== null && typeof row === 'object') : [];
}

export function children(row: object, nested: NestedTable | undefined): object[] {
  return rowsOf(nested && value(row, nested.field));
}

const isText = (column: Column) => (column.type ?? 'text') === 'text';
const missing = (v: unknown) => v === null || v === undefined || v === '';

function keyOf(row: object, column: Column): Key {
  const v = value(row, column.field);
  if (missing(v)) return null;
  switch (column.type) {
    case 'number':
      return number(v);
    case 'date':
      return day(v);
    case 'status': {
      const place = column.choices?.findIndex(c => c.value === v) ?? -1;
      return place < 0 ? (column.choices?.length ?? 0) : place;
    }
    default:
      return sortKey(String(v));
  }
}

/** Sorts positions by several key lists. Missing keys come last in either direction. */
function sortPositions(positions: number[], sorted: { keys: Key[]; sign: 1 | -1 }[]): number[] {
  return positions.sort((a, b) => {
    for (const { keys, sign } of sorted) {
      const x = keys[a]!;
      const y = keys[b]!;
      if (x === y) continue;
      if (x === null) return 1;
      if (y === null) return -1;
      return x < y ? -sign : sign;
    }
    return a - b;
  });
}

/** The sort order without unknown columns and without the same column twice. */
export function knownSort(sort: SortColumn[], columns: Column[]): SortColumn[] {
  return sort.filter((s, i) => columns.some(c => c.field === s.field) && sort.findIndex(t => t.field === s.field) === i);
}

/** Whether a filter narrows anything down in a column of this type. */
export function isActive(filter: Filter | undefined, column: Column): boolean {
  if (!filter) return false;
  switch (column.type) {
    case 'status':
      return Array.isArray(filter.values) && filter.values.length > 0;
    case 'number':
      return number(filter.from) !== null || number(filter.to) !== null;
    case 'date':
      return day(filter.from) !== null || day(filter.to) !== null;
    default:
      return !!filter.text;
  }
}

/**
 * An active filter with only what counts for the type of its column, as a server reads it:
 * numbers as numbers, dates as days, and no empty ends.
 */
export function cleanFilter(filter: Filter, column: Column): Filter {
  if (column.type === 'status') return { values: filter.values!.map(String) };
  if (column.type !== 'number' && column.type !== 'date') return { text: String(filter.text) };
  const read = column.type === 'number' ? number : day;
  const from = read(filter.from);
  const to = read(filter.to);
  return { ...(from !== null && { from }), ...(to !== null && { to }) };
}

/** A nested table: its rows in a sort order of its own. */
export function sortRows<R extends object>(rows: R[], columns: Column[], sort: SortColumn[]): R[] {
  const sorted = knownSort(sort, columns).map(({ field, direction }) => {
    const column = columns.find(c => c.field === field)!;
    return { keys: rows.map(r => keyOf(r, column)), sign: direction === 'desc' ? (-1 as const) : (1 as const) };
  });
  if (!sorted.length) return rows;
  return sortPositions(rows.map((_, i) => i), sorted).map(i => rows[i]!);
}

/**
 * The rows of the main table. It keeps what it has lower-cased and built keys for, so make a
 * new one when the rows or the columns change.
 */
export class RowIndex<R extends object = object> {
  readonly #rows: R[];
  readonly #columns: Column[];
  readonly #nested: NestedTable | undefined;
  readonly #lowered = new Map<string, string[]>();
  readonly #keys = new Map<string, Key[]>();
  #searchable: string[] | undefined;

  constructor(rows: R[], columns: Column[], nested?: NestedTable) {
    this.#rows = rows;
    this.#columns = columns;
    this.#nested = nested;
  }

  /** All rows that match the search and the filters, sorted. Paging is left to the caller. */
  query(view: View): R[] {
    let positions = this.#rows.map((_, i) => i);
    if (view.search) {
      const wanted = lower(view.search);
      const searchable = this.#search();
      positions = positions.filter(i => searchable[i]!.includes(wanted));
    }
    for (const column of this.#columns) {
      const filter = view.filters[column.field];
      if (isActive(filter, column)) positions = this.#filter(positions, column, filter!);
    }
    const sorted = knownSort(view.sort, this.#columns).map(({ field, direction }) => ({
      keys: this.#sortKeys(this.#columns.find(c => c.field === field)!),
      sign: direction === 'desc' ? (-1 as const) : (1 as const),
    }));
    if (sorted.length) sortPositions(positions, sorted);
    return positions.map(i => this.#rows[i]!);
  }

  /** For each row, the values that search looks in: its own text and that of all rows below it. */
  #search(): string[] {
    if (this.#searchable) return this.#searchable;
    const collect = (row: object, columns: Column[], nested: NestedTable | undefined, into: string[]) => {
      for (const column of columns) {
        const v = value(row, column.field);
        if (isText(column) && !missing(v)) into.push(String(v));
      }
      for (const child of children(row, nested)) collect(child, nested!.columns, nested!.nested, into);
      return into;
    };
    // The separator cannot be typed, so no search runs from one value into the next.
    return (this.#searchable = this.#rows.map(r => lower(collect(r, this.#columns, this.#nested, []).join('\u0000'))));
  }

  #filter(positions: number[], column: Column, filter: Filter): number[] {
    const field = column.field;
    if (column.type === 'status') {
      const values = new Set<unknown>(filter.values);
      return positions.filter(i => values.has(value(this.#rows[i]!, field)));
    }
    if (column.type === 'number' || column.type === 'date') {
      const read: (v: unknown) => string | number | null = column.type === 'number' ? number : day;
      const from = read(filter.from);
      const to = read(filter.to);
      const keys = this.#sortKeys(column);
      return positions.filter(i => {
        const key = keys[i]!;
        return key !== null && (from === null || key >= from) && (to === null || key <= to);
      });
    }
    let lowered = this.#lowered.get(field);
    if (!lowered) {
      lowered = this.#rows.map(r => lower(String(value(r, field) ?? '')));
      this.#lowered.set(field, lowered);
    }
    const wanted = lower(String(filter.text));
    return positions.filter(i => lowered[i]!.includes(wanted));
  }

  #sortKeys(column: Column): Key[] {
    let keys = this.#keys.get(column.field);
    if (!keys) {
      keys = this.#rows.map(r => keyOf(r, column));
      this.#keys.set(column.field, keys);
    }
    return keys;
  }
}
