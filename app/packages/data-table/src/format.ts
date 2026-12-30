import type { Column } from './types.ts';

export const MISSING = '–';

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

const numberFormats = new Map<string, Intl.NumberFormat>();
const dateFormats = new Map<string, Intl.DateTimeFormat>();

/** The locale if the browser knows how to use it. */
function usable(locale: string | undefined): string | undefined {
  if (!locale) return undefined;
  try {
    return Intl.NumberFormat.supportedLocalesOf(locale).length ? locale : undefined;
  } catch {
    return undefined;
  }
}

function numberFormat(locale: string | undefined, decimals: number | undefined): Intl.NumberFormat {
  const key = `${locale}|${decimals}`;
  let format = numberFormats.get(key);
  if (!format) {
    format = new Intl.NumberFormat(usable(locale) ?? 'en-US', {
      minimumFractionDigits: decimals ?? 0,
      maximumFractionDigits: decimals ?? 10,
    });
    numberFormats.set(key, format);
  }
  return format;
}

/** A number of rows, as in page info. */
export function formatCount(count: number, locale?: string): string {
  return numberFormat(locale, 0).format(count);
}

/** The day of a `YYYY-MM-DD` value (a time after it is ignored), or null if it is none. */
export function day(value: unknown): string | null {
  if (value instanceof Date) return Number.isNaN(value.getTime()) ? null : dayOf(value);
  const match = typeof value === 'string' ? /^\d{4}-\d{2}-\d{2}(?=$|[T ])/.exec(value) : null;
  if (!match) return null;
  // Only a day that is in the calendar: 30 February would otherwise turn into a day in March.
  const time = Date.parse(`${match[0]}T00:00:00Z`);
  return !Number.isNaN(time) && new Date(time).toISOString().startsWith(match[0]) ? match[0] : null;
}

/** The day that a `Date` was made with: midnight in UTC, as from a string, or else local time. */
function dayOf(date: Date): string {
  const utc = date.toISOString();
  if (utc.endsWith('T00:00:00.000Z')) return utc.slice(0, 10);
  const two = (n: number) => String(n).padStart(2, '0');
  return `${String(date.getFullYear()).padStart(4, '0')}-${two(date.getMonth() + 1)}-${two(date.getDate())}`;
}

/** A number, or null for a missing value or one that is no number. */
export function number(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const result = Number(value);
  return Number.isFinite(result) ? result : null;
}

export function formatDate(value: unknown, locale?: string): string {
  const iso = day(value);
  if (!iso) return MISSING;
  const [year, month, date] = iso.split('-').map(Number) as [number, number, number];
  const known = usable(locale);
  if (!known) return `${date} ${MONTHS[month - 1]} ${year}`;
  let format = dateFormats.get(known);
  if (!format) {
    // UTC on both sides, so that the day is the same in every time zone.
    format = new Intl.DateTimeFormat(known, { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });
    dateFormats.set(known, format);
  }
  return format.format(Date.parse(`${iso}T00:00:00Z`));
}

/** The text of a cell. */
export function formatValue(value: unknown, column: Column, locale?: string): string {
  if (value === null || value === undefined || value === '') return MISSING;
  switch (column.type) {
    case 'date':
      return formatDate(value, locale);
    case 'number': {
      const n = number(value);
      return n === null ? MISSING : numberFormat(locale, column.decimals).format(n);
    }
    case 'status':
      return column.choices?.find(c => c.value === value)?.label ?? String(value);
    default:
      return String(value);
  }
}
