/** How a user's actions change the query. */
import type { Column, Filter, PageSize, Query, Sort } from './types.ts';

export const DEFAULT_PAGE_SIZE = 25;
export const PAGE_SIZES: readonly PageSize[] = [10, 25, 50, 100, 'all'];

export function emptyQuery(pageSize: PageSize = DEFAULT_PAGE_SIZE): Query {
  return { search: '', filters: [], sort: null, page: 1, pageSize };
}

/** Ascending, then descending, then the original order. */
export function nextSort(current: Sort | null, field: string): Sort | null {
  if (current?.field !== field) return { field, direction: 'asc' };
  return current.direction === 'asc' ? { field, direction: 'desc' } : null;
}

/** A filter that limits nothing is not a filter. */
export function isActive(filter: Filter): boolean {
  switch (filter.type) {
    case 'text':
      return filter.text !== '';
    case 'choices':
      return filter.values.length > 0;
    default:
      return (filter.from ?? '') !== '' || (filter.to ?? '') !== '';
  }
}

/** Sets or removes the filter of one column, and keeps the order of the columns. */
export function withFilter(
  filters: readonly Filter[],
  columns: readonly Column[],
  field: string,
  filter: Filter | null,
): Filter[] {
  const next = filters.filter((existing) => existing.field !== field);
  if (filter && isActive(filter)) next.push(filter);
  const position = new Map(columns.map((column, index) => [column.field, index]));
  return next.sort((a, b) => (position.get(a.field) ?? 0) - (position.get(b.field) ?? 0));
}

export function parsePageSize(value: unknown): PageSize | null {
  if (value === 'all') return 'all';
  const number = Number(value);
  return Number.isInteger(number) && number > 0 ? number : null;
}
