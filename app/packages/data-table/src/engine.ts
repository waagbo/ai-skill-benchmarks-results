/**
 * Search, filters, sorting and paging for rows that are in the browser.
 *
 * A server that serves the same table has to follow the same rules.
 * `demo/Server/OrderQuery.cs` is the C# copy, and `tests/e2e/parity.spec.ts` compares the two.
 */
import type { Column, Filter, Page, Query, Row, Sort } from './types.ts';
import { choicesOf, dayOf, fieldOf, numberOf, textOf } from './values.ts';

/** The root collation: letters with accents sort with their base letter. */
const collator = new Intl.Collator('en');

type Key = string | number | null;

function compareKeys(a: string | number, b: string | number): number {
  if (typeof a === 'number' && typeof b === 'number') return a - b;
  return collator.compare(a as string, b as string);
}

/** The value that decides where a row goes. `null` is an empty value. */
function sortKeyOf(column: Column, rows: readonly Row[]): (row: Row) => Key {
  const { field } = column;
  switch (column.type) {
    case 'number':
      return (row) => numberOf(fieldOf(row, field));
    case 'date':
      // As a number (20260313), so that dates do not go through the collator.
      return (row) => {
        const day = dayOf(fieldOf(row, field));
        return day === null ? null : Number(day.replaceAll('-', ''));
      };
    case 'status': {
      // Without declared choices there is no order to follow, so the values sort as text.
      if (!column.choices) return (row) => textOf(fieldOf(row, field)) || null;
      const ranks = new Map(choicesOf(column, rows).map((choice, rank) => [choice.value, rank]));
      return (row) => {
        const value = textOf(fieldOf(row, field));
        return value === '' ? null : (ranks.get(value) ?? ranks.size);
      };
    }
    default:
      return (row) => textOf(fieldOf(row, field)) || null;
  }
}

/**
 * Sorts a copy of the rows. Rows with the same value keep their order, and rows
 * without a value come last in both directions.
 */
export function sortRows<TRow extends Row>(
  rows: readonly TRow[],
  columns: readonly Column[],
  sort: Sort | null,
): readonly TRow[] {
  const column = sort && columns.find((candidate) => candidate.field === sort.field);
  if (!sort || !column) return rows;

  const keyOf = sortKeyOf(column, rows);
  const sign = sort.direction === 'asc' ? 1 : -1;
  return rows
    .map((row) => ({ row, key: keyOf(row) }))
    .sort((a, b) => {
      if (a.key === null) return b.key === null ? 0 : 1;
      if (b.key === null) return -1;
      return sign * compareKeys(a.key, b.key);
    })
    .map((entry) => entry.row);
}

type Predicate = (row: Row) => boolean;

function filterPredicate(filter: Filter): Predicate {
  const { field } = filter;
  switch (filter.type) {
    case 'text': {
      const needle = filter.text.toLowerCase();
      return (row) => textOf(fieldOf(row, field)).toLowerCase().includes(needle);
    }
    case 'choices': {
      const values = new Set(filter.values);
      return (row) => values.has(textOf(fieldOf(row, field)));
    }
    case 'number': {
      const { from = -Infinity, to = Infinity } = filter;
      return (row) => {
        const value = numberOf(fieldOf(row, field));
        return value !== null && value >= from && value <= to;
      };
    }
    case 'date': {
      const { from, to } = filter;
      return (row) => {
        const day = dayOf(fieldOf(row, field));
        return day !== null && (!from || day >= from) && (!to || day <= to);
      };
    }
  }
}

/** The rows that match the search and all filters, in their original order. */
export function filterRows<TRow extends Row>(
  rows: readonly TRow[],
  columns: readonly Column[],
  search: string,
  filters: readonly Filter[],
): readonly TRow[] {
  const predicates: Predicate[] = filters.map(filterPredicate);

  if (search !== '') {
    const needle = search.toLowerCase();
    const fields = columns
      .filter((column) => (column.type ?? 'text') === 'text')
      .map((column) => column.field);
    predicates.unshift((row) =>
      fields.some((field) => textOf(fieldOf(row, field)).toLowerCase().includes(needle)),
    );
  }

  if (predicates.length === 0) return rows;
  return rows.filter((row) => predicates.every((matches) => matches(row)));
}

/** The number of the last page. A table without rows has one empty page. */
export function lastPage(total: number, pageSize: Query['pageSize']): number {
  return pageSize === 'all' ? 1 : Math.max(1, Math.ceil(total / pageSize));
}

/** One page of the rows that match, as a server would return it. */
export function applyQuery<TRow extends Row>(
  rows: readonly TRow[],
  columns: readonly Column[],
  query: Query,
): Page<TRow> {
  const matching = sortRows(filterRows(rows, columns, query.search, query.filters), columns, query.sort);
  const total = matching.length;
  if (query.pageSize === 'all') return { rows: matching, total };
  const start = (Math.min(query.page, lastPage(total, query.pageSize)) - 1) * query.pageSize;
  return { rows: matching.slice(start, start + query.pageSize), total };
}
