import type { Column, Row, SortEntry } from '../types.js';
import { dateOf, isEmpty, valueOf } from './format.js';

const collator = new Intl.Collator('en');
const EMPTY = -1;

/** The place of each row's value among the values of a column; EMPTY for no value. */
function ranks(rows: readonly Row[], column: Column): Int32Array {
  const keys = rows.map((row) => sortKey(valueOf(row, column.field), column));
  const distinct = [...new Set(keys)].filter((key) => key !== null);
  const compare =
    typeof distinct[0] === 'number'
      ? (a: string | number, b: string | number) => (a as number) - (b as number)
      : (a: string | number, b: string | number) => collator.compare(a as string, b as string);
  distinct.sort(compare);

  const places = new Map<string | number, number>();
  let place = 0;
  distinct.forEach((key, index) => {
    if (index > 0 && compare(distinct[index - 1] as string | number, key) !== 0) place++;
    places.set(key, place);
  });
  return Int32Array.from(keys, (key) => (key === null ? EMPTY : (places.get(key) ?? EMPTY)));
}

function sortKey(value: unknown, column: Column): string | number | null {
  if (isEmpty(value)) return null;
  switch (column.type) {
    case 'number': {
      const number = Number(value);
      return Number.isNaN(number) ? null : number;
    }
    case 'status': {
      // By the order of the choices; a value that is not among them comes after.
      const index = column.choices?.findIndex((choice) => choice.value === value) ?? -1;
      return index < 0 ? (column.choices?.length ?? 0) : index;
    }
    case 'date':
      return dateOf(value);
    default:
      return String(value);
  }
}

/**
 * Returns a function that gives the indices of the rows in sorted order. Ranks are kept per column,
 * so only the first sort by a column compares text. Full ties keep their original order.
 */
export function createSorter(rows: readonly Row[], columns: readonly Column[]) {
  const cache = new Map<string, Int32Array>();
  const ranksOf = (column: Column) => {
    let found = cache.get(column.field);
    if (!found) cache.set(column.field, (found = ranks(rows, column)));
    return found;
  };

  return (sort: readonly SortEntry[]): number[] => {
    const keys = sort.flatMap(({ field, direction }) => {
      const column = columns.find((candidate) => candidate.field === field);
      return column ? [{ ranks: ranksOf(column), sign: direction === 'ascending' ? 1 : -1 }] : [];
    });
    const order = Array.from(rows.keys());
    if (keys.length === 0) return order;

    order.sort((a, b) => {
      for (const { ranks, sign } of keys) {
        const x = ranks[a] as number;
        const y = ranks[b] as number;
        if (x === y) continue;
        if (x === EMPTY || y === EMPTY) return x === EMPTY ? 1 : -1;
        return (x - y) * sign;
      }
      return a - b;
    });
    return order;
  };
}

/** The sort after a click on a heading; `adding` (Shift) keeps the other columns. */
export function nextSort(sort: readonly SortEntry[], field: string, adding: boolean): SortEntry[] {
  const current = sort.find((entry) => entry.field === field);
  const next: SortEntry | undefined = !current
    ? { field, direction: 'ascending' }
    : current.direction === 'ascending'
      ? { field, direction: 'descending' }
      : undefined;
  if (!adding) return next ? [next] : [];
  if (!current) return [...sort, next as SortEntry];
  return sort.flatMap((entry) => (entry !== current ? [entry] : next ? [next] : []));
}
