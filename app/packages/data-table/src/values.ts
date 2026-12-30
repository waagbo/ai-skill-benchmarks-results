/** Reading and formatting the values of rows. */
import type { Choice, Column } from './types.ts';

export const EMPTY_TEXT = '–';

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

export function valueOf(row: object, field: string): unknown {
  return (row as Record<string, unknown>)[field];
}

export function isEmpty(value: unknown): value is null | undefined | '' {
  return value === null || value === undefined || value === '';
}

export function numberValue(value: unknown): number | null {
  if (typeof value === 'number') return Number.isFinite(value) ? value : null;
  if (typeof value !== 'string' || value.trim() === '') return null;
  const number = Number(value);
  return Number.isFinite(number) ? number : null;
}

/** An ISO text that sorts in time order, starting with `YYYY-MM-DD`. */
export function dateValue(value: unknown): string | null {
  if (typeof value === 'string') return /^\d{4}-\d{2}-\d{2}/.test(value) ? value : null;
  if (!(value instanceof Date) || Number.isNaN(value.getTime())) return null;
  // The day the user sees, not the day in UTC.
  return new Date(value.getTime() - value.getTimezoneOffset() * 60_000).toISOString().slice(0, -1);
}

export function choicesOf(column: Column): Choice[] {
  return (column.choices ?? []).map((choice) => (typeof choice === 'string' ? { value: choice } : choice));
}

/** From a value of a status column to the text that is shown for it. */
export function labelsOf(column: Column): Map<string, string> {
  return new Map(choicesOf(column).map((choice) => [choice.value, choice.label ?? choice.value]));
}

const formatters = new Map<number | null, Intl.NumberFormat>();

export function formatNumber(value: number, decimals: number | null = null): string {
  let formatter = formatters.get(decimals);
  if (!formatter) {
    formatter = new Intl.NumberFormat('en-GB', {
      minimumFractionDigits: decimals ?? 0,
      maximumFractionDigits: decimals ?? 6,
    });
    formatters.set(decimals, formatter);
  }
  return formatter.format(value);
}

export function formatDate(value: string): string {
  const day = Number(value.slice(8, 10));
  const month = MONTHS[Number(value.slice(5, 7)) - 1];
  return month ? `${day} ${month} ${value.slice(0, 4)}` : value;
}

export function formatValue(value: unknown, column: Column): string {
  if (isEmpty(value)) return EMPTY_TEXT;
  switch (column.type) {
    case 'number': {
      const number = numberValue(value);
      return number === null ? String(value) : formatNumber(number, column.decimals);
    }
    case 'date': {
      const date = dateValue(value);
      return date === null ? String(value) : formatDate(date);
    }
    case 'status':
      return labelsOf(column).get(String(value)) ?? String(value);
    default:
      return String(value);
  }
}
