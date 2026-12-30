/**
 * Search, filters and sorting for rows that are all in the browser. No DOM.
 *
 * A server that gives the same rows in the same order has to follow the same rules.
 * The demo's C# version is in demo/DemoSite/OrderStore.cs: change both together.
 */
import type { Column, Filter, Filters, Sort } from './types.js';

const MARKS = /\p{M}/gu;
/** Letters that carry their mark inside the letter itself, so decomposing does not remove it. */
const LETTERS: Record<string, string> = { ø: 'o', æ: 'ae', œ: 'oe', ß: 'ss', đ: 'd', ð: 'd', ł: 'l' };

/** English alphabetical order without depending on the ICU version: Å with A, Ö and Ø with O. */
export function sortKey(text: string): string {
  return text
    .toLowerCase()
    .normalize('NFD')
    .replace(MARKS, '')
    .replace(/[øæœßđðł]/g, letter => LETTERS[letter] ?? letter);
}

export function valueOf(row: object, field: string): unknown {
  return (row as Record<string, unknown>)[field];
}

export function toText(value: unknown): string | null {
  return value === null || value === undefined || value === '' ? null : String(value);
}

export function toNumber(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const number = Number(value);
  return Number.isNaN(number) ? null : number;
}

/** `YYYY-MM-DD`, optionally followed by a time. A `Date` counts as its local day. */
export function toDate(value: unknown): string | null {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return null;
    const pad = (n: number, width = 2) => String(n).padStart(width, '0');
    return `${pad(value.getFullYear(), 4)}-${pad(value.getMonth() + 1)}-${pad(value.getDate())}`;
  }
  return toText(value);
}

function compareStrings(a: string, b: string): number {
  return a < b ? -1 : a > b ? 1 : 0;
}

type Comparable = readonly [number | string, string] | null;

/** What a value sorts by. `null` is a row without a value: always last. */
function comparableFor(column: Column): (value: unknown) => Comparable {
  switch (column.type) {
    case 'number':
      return value => {
        const number = toNumber(value);
        return number === null ? null : [number, ''];
      };
    case 'date':
      return value => {
        const date = toDate(value);
        return date === null ? null : [date, ''];
      };
    case 'status': {
      const order = new Map((column.options ?? []).map((option, index) => [option.value, index]));
      return value => {
        const text = toText(value);
        if (text === null) return null;
        const index = order.get(text);
        // Values that are not among the options come after them, alphabetically.
        return index === undefined ? [order.size, sortKey(text)] : [index, ''];
      };
    }
    default:
      return value => {
        const text = toText(value);
        return text === null ? null : [sortKey(text), text.toLowerCase()];
      };
  }
}

/**
 * The rank of every row in ascending order. Equal values have the same rank,
 * and rows without a value have -1.
 */
function ranksOf(rows: readonly object[], column: Column): Int32Array {
  const comparable = comparableFor(column);
  const keys = rows.map(row => comparable(valueOf(row, column.field)));
  const compare = (a: NonNullable<Comparable>, b: NonNullable<Comparable>): number => {
    if (a[0] !== b[0]) return a[0] < b[0] ? -1 : 1;
    return compareStrings(a[1], b[1]);
  };
  const present: number[] = [];
  keys.forEach((key, index) => {
    if (key !== null) present.push(index);
  });
  present.sort((a, b) => compare(keys[a]!, keys[b]!));

  const ranks = new Int32Array(rows.length).fill(-1);
  let rank = 0;
  present.forEach((index, position) => {
    if (position > 0 && compare(keys[present[position - 1]!]!, keys[index]!) !== 0) rank++;
    ranks[index] = rank;
  });
  return ranks;
}

/** The row indexes in sorted order. Equal rows keep their original order in both directions. */
function orderOf(ranks: Int32Array, direction: Sort['direction']): number[] {
  const sign = direction === 'asc' ? 1 : -1;
  const order = Array.from({ length: ranks.length }, (_, index) => index);
  return order.sort((a, b) => {
    const rankA = ranks[a]!;
    const rankB = ranks[b]!;
    if (rankA === rankB) return a - b;
    if (rankA === -1) return 1;
    if (rankB === -1) return -1;
    return (rankA - rankB) * sign;
  });
}

export function sortRows<Row extends object>(
  rows: readonly Row[],
  columns: readonly Column[],
  sort: Sort | null,
): readonly Row[] {
  const column = sort && columns.find(candidate => candidate.field === sort.field);
  if (!sort || !column) return rows;
  return orderOf(ranksOf(rows, column), sort.direction).map(index => rows[index]!);
}

export function isActive(filter: Filter): boolean {
  switch (filter.type) {
    case 'text':
      return filter.value !== '';
    case 'status':
      return filter.values.length > 0;
    default:
      return (filter.from ?? '') !== '' || (filter.to ?? '') !== '';
  }
}

/**
 * Search, filters and sorting over one set of rows. What is expensive to compute
 * is kept, so create a new engine when the rows or the columns change.
 */
export class Engine<Row extends object> {
  readonly #rows: readonly Row[];
  readonly #columns: readonly Column[];
  readonly #lower = new Map<string, (string | null)[]>();
  readonly #ranks = new Map<string, Int32Array>();

  constructor(rows: readonly Row[], columns: readonly Column[]) {
    this.#rows = rows;
    this.#columns = columns;
  }

  #lowerCase(field: string): (string | null)[] {
    let texts = this.#lower.get(field);
    if (!texts) {
      texts = this.#rows.map(row => toText(valueOf(row, field))?.toLowerCase() ?? null);
      this.#lower.set(field, texts);
    }
    return texts;
  }

  #test(field: string, filter: Filter): ((index: number) => boolean) | null {
    if (!isActive(filter)) return null;
    switch (filter.type) {
      case 'text': {
        const texts = this.#lowerCase(field);
        const wanted = filter.value.toLowerCase();
        return index => texts[index]?.includes(wanted) ?? false;
      }
      case 'status': {
        const wanted = new Set(filter.values);
        return index => {
          const text = toText(valueOf(this.#rows[index]!, field));
          return text !== null && wanted.has(text);
        };
      }
      case 'number': {
        const from = toNumber(filter.from);
        const to = toNumber(filter.to);
        return index => {
          const number = toNumber(valueOf(this.#rows[index]!, field));
          return number !== null && (from === null || number >= from) && (to === null || number <= to);
        };
      }
      case 'date': {
        const from = toDate(filter.from);
        const to = toDate(filter.to);
        return index => {
          const date = toDate(valueOf(this.#rows[index]!, field))?.slice(0, 10) ?? null;
          return date !== null && (from === null || date >= from) && (to === null || date <= to);
        };
      }
    }
  }

  /** The rows that match, in the order to show them. */
  run(search: string, filters: Filters, sort: Sort | null): Row[] {
    const tests: ((index: number) => boolean)[] = [];
    if (search !== '') {
      const wanted = search.toLowerCase();
      const texts = this.#columns
        .filter(column => (column.type ?? 'text') === 'text')
        .map(column => this.#lowerCase(column.field));
      tests.push(index => texts.some(column => column[index]?.includes(wanted)));
    }
    for (const [field, filter] of Object.entries(filters)) {
      const test = this.#test(field, filter);
      if (test) tests.push(test);
    }

    const column = sort && this.#columns.find(candidate => candidate.field === sort.field);
    let order: number[] | null = null;
    if (sort && column) {
      let ranks = this.#ranks.get(column.field);
      if (!ranks) {
        ranks = ranksOf(this.#rows, column);
        this.#ranks.set(column.field, ranks);
      }
      order = orderOf(ranks, sort.direction);
    }

    const result: Row[] = [];
    for (let position = 0; position < this.#rows.length; position++) {
      const index = order ? order[position]! : position;
      if (tests.every(test => test(index))) result.push(this.#rows[index]!);
    }
    return result;
  }
}
