/** The text of values, filters and counts. */
import type { Choice, Column, Filter, PageSize, Row } from './types.ts';
import { choiceOf, dayOf, numberOf, textOf } from './values.ts';

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

const numberFormats = new Map<number | undefined, Intl.NumberFormat>();

export function formatNumber(value: number, decimals?: number | null): string {
  const places = decimals ?? undefined;
  let format = numberFormats.get(places);
  if (!format) {
    format = new Intl.NumberFormat(
      'en-US',
      places === undefined
        ? { maximumFractionDigits: 10 }
        : { minimumFractionDigits: places, maximumFractionDigits: places },
    );
    numberFormats.set(places, format);
  }
  return format.format(value);
}

/** `2026-03-13` becomes `13 Mar 2026`. */
export function formatDay(day: string): string {
  const [year, month, date] = day.split('-');
  return `${Number(date)} ${MONTHS[Number(month) - 1] ?? month} ${year}`;
}

export function choiceLabel(choices: readonly (string | Choice)[] | undefined, value: string): string {
  const choice = choices?.map(choiceOf).find((candidate) => candidate.value === value);
  return choice?.label ?? value;
}

/** The text of a cell, or `null` when there is no value to show. */
export function formatValue(column: Column, value: unknown): string | null {
  switch (column.type) {
    case 'number': {
      const number = numberOf(value);
      return number === null ? null : formatNumber(number, column.decimals);
    }
    case 'date': {
      const day = dayOf(value);
      return day === null ? null : formatDay(day);
    }
    case 'status': {
      const text = textOf(value);
      return text === '' ? null : choiceLabel(column.choices, text);
    }
    default:
      return textOf(value) || null;
  }
}

/** The text of an active filter, such as `Total: 5,000.00 – 20,000.00`. */
export function describeFilter(column: Column, filter: Filter): string {
  return `${column.header}: ${describeFilterValue(column, filter)}`;
}

function describeFilterValue(column: Column, filter: Filter): string {
  switch (filter.type) {
    case 'text':
      return `“${filter.text}”`;
    case 'choices':
      return filter.values.map((value) => choiceLabel(column.choices, value)).join(', ');
    case 'number':
      return describeRange(filter.from, filter.to, (value) => formatNumber(value, column.decimals));
    case 'date':
      return describeRange(filter.from, filter.to, formatDay);
  }
}

function describeRange<T>(from: T | undefined, to: T | undefined, format: (value: T) => string): string {
  if (from !== undefined && to !== undefined) return `${format(from)} – ${format(to)}`;
  if (from !== undefined) return `from ${format(from)}`;
  return to !== undefined ? `up to ${format(to)}` : '';
}

/** Which rows are shown, and of how many: `1–25 of 246`. */
export function formatPageInfo(page: number, pageSize: PageSize, total: number): string {
  const first = total === 0 ? 0 : pageSize === 'all' ? 1 : (page - 1) * pageSize + 1;
  const last = pageSize === 'all' ? total : Math.min(total, page * pageSize);
  return `${formatNumber(first)}–${formatNumber(last)} of ${formatNumber(total)}`;
}

/** A name for a row that a screen reader can say: the value of its first column. */
export function rowName(row: Row, columns: readonly Column[]): string {
  const column = columns[0];
  if (!column) return 'row';
  return formatValue(column, (row as Record<string, unknown>)[column.field]) ?? 'row';
}
