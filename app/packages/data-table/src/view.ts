// The rules for the view: sort clicks, pages and the text of active filters.
import { formatDate, formatValue, number, day } from './format.ts';
import type { Column, Filter, PageSize, SortColumn, View } from './types.ts';

export const PAGE_SIZES: readonly PageSize[] = [10, 25, 50, 100, 'all'];

export const MAX_TEXT = 200;

/** The sort order after a click on the heading of `field`. */
export function clickSort(sort: SortColumn[], field: string, shift: boolean): SortColumn[] {
  const current = sort.find(s => s.field === field);
  if (shift) {
    if (!current) return [...sort, { field, direction: 'asc' }];
    if (current.direction === 'asc') return sort.map(s => (s === current ? { field, direction: 'desc' } : s));
    return sort.filter(s => s !== current);
  }
  if (!current || sort.length > 1) return [{ field, direction: 'asc' }];
  return current.direction === 'asc' ? [{ field, direction: 'desc' }] : [];
}

export interface PageInfo {
  /** The page that shows, never past the end. */
  page: number;
  last: number;
  /** The first row of the page, counted from 0, and the one after its last row. */
  start: number;
  end: number;
}

export function pageInfo(total: number, page: number, pageSize: PageSize): PageInfo {
  const size = pageSize === 'all' ? Math.max(total, 1) : pageSize;
  const last = Math.max(1, Math.ceil(total / size));
  const current = Math.min(Math.max(1, page), last);
  const start = (current - 1) * size;
  return { page: current, last, start, end: Math.min(start + size, total) };
}

export function filterLabel(column: Column, filter: Filter, locale?: string): string {
  switch (column.type) {
    case 'status': {
      const chosen = (column.choices ?? []).filter(c => filter.values?.includes(c.value));
      return `${column.header}: ${chosen.map(c => c.label ?? c.value).join(', ')}`;
    }
    case 'number':
    case 'date': {
      const read = column.type === 'number' ? number : day;
      const show = (v: unknown) => (column.type === 'date' ? formatDate(v, locale) : formatValue(v, column, locale));
      const from = read(filter.from) === null ? null : show(filter.from);
      const to = read(filter.to) === null ? null : show(filter.to);
      const range = from !== null && to !== null ? `${from} – ${to}` : from !== null ? `from ${from}` : `to ${to}`;
      return `${column.header}: ${range}`;
    }
    default:
      return `${column.header}: “${filter.text}”`;
  }
}

/**
 * What an application sets, cut down to what a view can be. A member that is left out stays
 * out; a value of the wrong kind becomes the empty one, and an unknown page size is dropped.
 */
export function normalizeView(view: Partial<View>): Partial<View> {
  const result: Partial<View> = {};
  if ('search' in view) result.search = typeof view.search === 'string' ? view.search : '';
  if ('filters' in view) result.filters = view.filters && typeof view.filters === 'object' ? structuredClone(view.filters) : {};
  if ('sort' in view) {
    const list = Array.isArray(view.sort) ? view.sort : [];
    result.sort = list
      .filter((s, i) => s && list.findIndex(t => t?.field === s.field) === i)
      .map(s => ({ field: s.field, direction: s.direction === 'desc' ? 'desc' : 'asc' }));
  }
  if ('page' in view) result.page = Number.isFinite(view.page) ? Math.max(1, Math.trunc(view.page!)) : 1;
  if (PAGE_SIZES.includes(view.pageSize as PageSize)) result.pageSize = view.pageSize;
  return result;
}

function canonical(value: unknown): string {
  return JSON.stringify(value, (_, v: unknown) =>
    v && typeof v === 'object' && !Array.isArray(v)
      ? Object.fromEntries(Object.entries(v).sort(([a], [b]) => (a < b ? -1 : 1)))
      : v,
  );
}

export function sameValue(a: unknown, b: unknown): boolean {
  return canonical(a) === canonical(b);
}
