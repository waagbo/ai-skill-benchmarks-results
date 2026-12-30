/**
 * Search, filters, sorting and paging of rows in the browser.
 *
 * A server has to give the same rows in the same order, so the rules are few:
 * - Text is compared without regard to case, by containment.
 * - Text is sorted by the collation of the Unicode standard (`Intl.Collator('en')`).
 * - Rows with an equal value keep their original order, in both directions.
 * - Rows without a value come last, in both directions, and match no filter.
 */
import type { Column, Filter, Page, Query, Sort } from './types.ts';
import { dateValue, isEmpty, labelsOf, numberValue, valueOf } from './values.ts';

const collator = new Intl.Collator('en');

type SortKey = string | number | null;

function sortKeys(rows: ReadonlyArray<object>, column: Column): SortKey[] {
  const { field, type } = column;
  switch (type) {
    case 'number':
      return rows.map((row) => numberValue(valueOf(row, field)));
    case 'date':
      return rows.map((row) => dateValue(valueOf(row, field)));
    case 'status': {
      const labels = labelsOf(column);
      return rows.map((row) => {
        const value = valueOf(row, field);
        return isEmpty(value) ? null : (labels.get(String(value)) ?? String(value));
      });
    }
    default:
      return rows.map((row) => {
        const value = valueOf(row, field);
        return isEmpty(value) ? null : String(value);
      });
  }
}

/**
 * The place of each text in the collation, as a number. Comparing text is slow and columns
 * often repeat their values, so each value is compared once and not once per row.
 */
function ranks(keys: SortKey[]): SortKey[] {
  const values = [...new Set(keys)].filter((key) => key !== null) as string[];
  values.sort(collator.compare);
  const rankOf = new Map<SortKey, number>();
  let rank = 0;
  values.forEach((value, index) => {
    // Texts the collation holds to be equal share a place.
    if (index > 0 && collator.compare(values[index - 1] as string, value) !== 0) rank++;
    rankOf.set(value, rank);
  });
  return keys.map((key) => (key === null ? null : (rankOf.get(key) as number)));
}

/** A sorted copy of the rows. */
export function sortRows<Row extends object>(
  rows: ReadonlyArray<Row>,
  columns: ReadonlyArray<Column>,
  sort: Sort | null,
): ReadonlyArray<Row> {
  const column = sort && columns.find((candidate) => candidate.field === sort.field);
  if (!sort || !column) return rows;

  const values = sortKeys(rows, column);
  const keys = column.type === 'number' || column.type === 'date' ? values : ranks(values);
  const sign = sort.direction === 'desc' ? -1 : 1;
  const order = Array.from({ length: rows.length }, (_, index) => index);

  // Array.prototype.sort is stable, which keeps equal rows in their original order.
  order.sort((left, right) => {
    const a = keys[left] as SortKey;
    const b = keys[right] as SortKey;
    if (a === null || b === null) return a === b ? 0 : a === null ? 1 : -1;
    return a < b ? -sign : a > b ? sign : 0;
  });

  return order.map((index) => rows[index] as Row);
}

function filterTest(filter: Filter): (value: unknown) => boolean {
  switch (filter.type) {
    case 'text': {
      const needle = filter.value.toLowerCase();
      return (value) => !isEmpty(value) && String(value).toLowerCase().includes(needle);
    }
    case 'choices': {
      const wanted = new Set(filter.values);
      return (value) => !isEmpty(value) && wanted.has(String(value));
    }
    case 'number': {
      const { from, to } = filter;
      return (value) => {
        const number = numberValue(value);
        return number !== null && (from === null || number >= from) && (to === null || number <= to);
      };
    }
    case 'date': {
      const { from, to } = filter;
      return (value) => {
        const day = dateValue(value)?.slice(0, 10);
        return day !== undefined && (from === null || day >= from) && (to === null || day <= to);
      };
    }
  }
}

/** The rows that match the search and all filters, in the order they came in. */
export function filterRows<Row extends object>(
  rows: ReadonlyArray<Row>,
  columns: ReadonlyArray<Column>,
  query: Pick<Query, 'search' | 'filters'>,
): ReadonlyArray<Row> {
  const tests: Array<(row: Row) => boolean> = [];

  if (query.search !== '') {
    const needle = query.search.toLowerCase();
    const fields = columns.filter((column) => (column.type ?? 'text') === 'text').map((column) => column.field);
    tests.push((row) =>
      fields.some((field) => {
        const value = valueOf(row, field);
        return !isEmpty(value) && String(value).toLowerCase().includes(needle);
      }),
    );
  }

  for (const filter of query.filters) {
    const column = columns.find((candidate) => candidate.field === filter.field);
    if (!column) continue;
    const test = filterTest(filter);
    tests.push((row) => test(valueOf(row, filter.field)));
  }

  return tests.length === 0 ? rows : rows.filter((row) => tests.every((test) => test(row)));
}

export function pageCount(total: number, pageSize: number | null): number {
  return pageSize === null ? 1 : Math.max(1, Math.ceil(total / pageSize));
}

export function slicePage<Row>(rows: ReadonlyArray<Row>, page: number, pageSize: number | null): ReadonlyArray<Row> {
  return pageSize === null ? rows : rows.slice((page - 1) * pageSize, page * pageSize);
}

/** Does with rows what a server has to do with a query. */
export function queryRows<Row extends object>(
  rows: ReadonlyArray<Row>,
  columns: ReadonlyArray<Column>,
  query: Query,
): Page<Row> {
  const matching = filterRows(sortRows(rows, columns, query.sort), columns, query);
  return { rows: slicePage(matching, query.page, query.pageSize), total: matching.length };
}
