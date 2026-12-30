// How values are written. The locale is the Format language.
import type { Column } from './types.ts';
import { choiceOf, dayOf, isEmpty } from './values.ts';

const DEFAULT_LOCALE = 'en-GB';
const numberFormats = new Map<string, Intl.NumberFormat>();
const dateFormats = new Map<string, Intl.DateTimeFormat>();

function formatNumber(value: number, decimals: number | undefined, locale: string): string {
  const key = `${locale} ${decimals ?? ''}`;
  let format = numberFormats.get(key);
  if (!format) {
    const digits = decimals == null ? {} : { minimumFractionDigits: decimals, maximumFractionDigits: decimals };
    numberFormats.set(key, (format = new Intl.NumberFormat(locale, digits)));
  }
  return format.format(value);
}

/** A date is a calendar date written year-month-day. It is read and written in UTC, so no time zone moves it. */
function formatDate(value: string, locale: string): string {
  const day = dayOf(value);
  if (!day) return value;
  let format = dateFormats.get(locale);
  if (!format) {
    format = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });
    dateFormats.set(locale, format);
  }
  // Unlike Date.UTC, this does not take a year below 100 to be one of the last century.
  const [year, month, date] = day.split('-').map(Number) as [number, number, number];
  const text = format.format(new Date(0).setUTCFullYear(year, month - 1, date));
  return locale.startsWith('en') ? text.replace(/\bSept\b/, 'Sep') : text;
}

export function formatValue(value: unknown, column: Column, locale = DEFAULT_LOCALE): string {
  if (isEmpty(value)) return '–';
  switch (column.type) {
    case 'number':
      return typeof value === 'number' ? formatNumber(value, column.decimals, locale) : String(value);
    case 'date':
      return formatDate(String(value), locale);
    case 'status':
      return choiceOf(column, value)?.label ?? String(value);
    default:
      return String(value);
  }
}
