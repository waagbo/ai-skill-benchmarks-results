/** How values are written. English, the same in every browser. */
import { toDate, toNumber, toText } from './query.js';
import type { Column, Filter, StatusOption } from './types.js';

export const EMPTY = '–';

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

const formatters = new Map<string, Intl.NumberFormat>();

function formatter(minimum: number, maximum: number): Intl.NumberFormat {
  const key = `${minimum}:${maximum}`;
  let found = formatters.get(key);
  if (!found) {
    found = new Intl.NumberFormat('en-GB', { minimumFractionDigits: minimum, maximumFractionDigits: maximum });
    formatters.set(key, found);
  }
  return found;
}

export function formatCount(count: number): string {
  return formatter(0, 0).format(count);
}

export function formatNumber(number: number, decimals?: number | null): string {
  return decimals == null ? formatter(0, 10).format(number) : formatter(decimals, decimals).format(number);
}

/** `2026-06-08` as `8 Jun 2026`. Anything else is shown as it is. */
export function formatDate(date: string): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(date);
  const month = match && MONTHS[Number(match[2]) - 1];
  return match && month ? `${Number(match[3])} ${month} ${match[1]}` : date;
}

export function optionOf(column: Column, value: string): StatusOption {
  return column.options?.find(option => option.value === value) ?? { value };
}

export function formatValue(column: Column, value: unknown): string {
  switch (column.type) {
    case 'number': {
      const number = toNumber(value);
      return number === null ? EMPTY : formatNumber(number, column.decimals);
    }
    case 'date': {
      const date = toDate(value);
      return date === null ? EMPTY : formatDate(date);
    }
    case 'status': {
      const text = toText(value);
      if (text === null) return EMPTY;
      return optionOf(column, text).label ?? text;
    }
    default:
      return toText(value) ?? EMPTY;
  }
}

/** The text of an active filter, such as `Total: 5,000.00 – 20,000.00`. */
export function describeFilter(column: Column, filter: Filter): string {
  return `${column.header}: ${describeValues(column, filter)}`;
}

function describeValues(column: Column, filter: Filter): string {
  switch (filter.type) {
    case 'text':
      return `“${filter.value}”`;
    case 'status': {
      const chosen = new Set(filter.values);
      const known = (column.options ?? []).filter(option => chosen.delete(option.value));
      return [...known.map(option => option.label ?? option.value), ...chosen].join(', ');
    }
    case 'number': {
      // Never round away what the user typed: the decimals of the column are the least shown.
      const number = (value: number) => formatter(column.decimals ?? 0, Math.max(column.decimals ?? 0, 10)).format(value);
      return describeRange(filter.from, filter.to, number);
    }
    case 'date':
      return describeRange(filter.from, filter.to, formatDate);
  }
}

function describeRange<T>(from: T | null | undefined, to: T | null | undefined, format: (value: T) => string): string {
  if (from != null && to != null) return `${format(from)} – ${format(to)}`;
  if (from != null) return `from ${format(from)}`;
  return to != null ? `up to ${format(to)}` : '';
}
