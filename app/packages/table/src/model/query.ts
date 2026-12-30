import type { Column, Filter, PageSize, SortEntry, TableQuery } from '../types.js';
import { dateOf } from './format.js';

export const PAGE_SIZES: readonly PageSize[] = [10, 25, 50, 100, 'all'];

export function defaultQuery(): TableQuery {
  return { search: '', filters: [], sort: [], page: 1, pageSize: 25 };
}

export function parsePageSize(value: unknown): PageSize | undefined {
  return PAGE_SIZES.find((size) => String(size) === String(value));
}

export function sameQuery(a: TableQuery, b: TableQuery): boolean {
  return JSON.stringify(a) === JSON.stringify(b);
}

/** Lays `part` over `current`. Values that make no sense are ignored. */
export function mergeQuery(current: TableQuery, part: Partial<TableQuery>): TableQuery {
  const next: TableQuery = {
    search: typeof part.search === 'string' ? part.search : current.search,
    filters: cleanFilters(part.filters) ?? current.filters,
    sort: cleanSort(part.sort) ?? current.sort,
    page: current.page,
    pageSize: parsePageSize(part.pageSize) ?? current.pageSize,
  };
  if (Number.isInteger(part.page) && (part.page as number) >= 1) next.page = part.page as number;
  else if (!sameQuery(current, next)) next.page = 1;
  return next;
}

/** The query without the entries that don't fit the columns. Before there are columns, all are kept. */
export function effectiveQuery(query: TableQuery, columns: readonly Column[]): TableQuery {
  if (columns.length === 0) return query;
  const byField = new Map(columns.map((column) => [column.field, column]));
  return {
    ...query,
    filters: query.filters.filter((filter) => {
      const column = byField.get(filter.field);
      return column !== undefined && fits(filter, column);
    }),
    sort: query.sort.filter((entry) => byField.has(entry.field)),
  };
}

function fits(filter: Filter, column: Column): boolean {
  const type = column.type ?? 'text';
  switch (filter.type) {
    case 'text':
      return type === 'text';
    case 'choices':
      return type === 'status';
    case 'range': {
      if (type !== 'number' && type !== 'date') return false;
      const bound = type === 'number' ? 'number' : 'string';
      return [filter.from, filter.to].every((end) => end === null || typeof end === bound);
    }
  }
}

function cleanFilters(value: unknown): Filter[] | undefined {
  if (!Array.isArray(value)) return undefined;
  if (!value.every(isFilter)) return undefined;
  const byField = new Map<string, Filter>();
  for (const filter of value) {
    if (isActive(filter)) byField.set(filter.field, copyFilter(filter));
  }
  return [...byField.values()];
}

function isFilter(value: unknown): value is Filter {
  if (typeof value !== 'object' || value === null) return false;
  const filter = value as Record<string, unknown>;
  if (typeof filter.field !== 'string') return false;
  if (filter.type === 'text') return typeof filter.text === 'string';
  if (filter.type === 'choices') {
    return Array.isArray(filter.values) && filter.values.every((item) => typeof item === 'string');
  }
  const isEnd = (end: unknown) => end === null || typeof end === 'string' || Number.isFinite(end);
  return filter.type === 'range' && isEnd(filter.from) && isEnd(filter.to);
}

function isActive(filter: Filter): boolean {
  if (filter.type === 'text') return filter.text.trim() !== '';
  if (filter.type === 'choices') return filter.values.length > 0;
  return [filter.from, filter.to].some((end) => end !== null && end !== '');
}

/** A copy with only the known properties, so that what the application does later changes nothing. */
function copyFilter(filter: Filter): Filter {
  const { field } = filter;
  if (filter.type === 'text') return { field, type: 'text', text: filter.text };
  if (filter.type === 'choices') return { field, type: 'choices', values: [...filter.values] };
  // The text of an end is a date; a server takes it without a time.
  const end = (value: number | string | null) =>
    value === '' ? null : typeof value === 'string' ? dateOf(value) : value;
  return { field, type: 'range', from: end(filter.from), to: end(filter.to) };
}

function cleanSort(value: unknown): SortEntry[] | undefined {
  if (!Array.isArray(value)) return undefined;
  const byField = new Map<string, SortEntry>();
  for (const item of value as unknown[]) {
    const entry = item as Partial<SortEntry> | null;
    if (typeof entry?.field !== 'string') return undefined;
    if (entry.direction !== 'ascending' && entry.direction !== 'descending') return undefined;
    if (!byField.has(entry.field))
      byField.set(entry.field, { field: entry.field, direction: entry.direction });
  }
  return [...byField.values()];
}
