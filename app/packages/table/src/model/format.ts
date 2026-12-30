import type { Column, Row } from '../types.js';

// Written out, because some locale data says "Sept".
const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
// A date, or a date with a time.
const ISO_DATE = /^(\d{4})-(\d{2})-(\d{2})(?:$|[T ])/;

export type Formatter = (value: unknown) => string;

export function valueOf(row: Row, field: string): unknown {
  return (row as Record<string, unknown>)[field];
}

/** The date of a date with a time, as YYYY-MM-DD; any other text as it is. The time plays no part. */
export function dateOf(value: unknown): string {
  const text = String(value);
  return ISO_DATE.test(text) ? text.slice(0, 10) : text;
}

export function isEmpty(value: unknown): value is null | undefined | '' {
  return value === null || value === undefined || value === '';
}

/** The text of a cell. Without a locale, numbers and dates look as in the reference. */
export function createFormatter(column: Column, locale?: string): Formatter {
  const format = byType(column, locale);
  return (value) => (isEmpty(value) ? '–' : format(value));
}

function byType(column: Column, locale: string | undefined): Formatter {
  switch (column.type) {
    case 'number': {
      const { decimals } = column;
      const numbers = new Intl.NumberFormat(
        locale ?? 'en-US',
        decimals === undefined
          ? { maximumFractionDigits: 3 }
          : { minimumFractionDigits: decimals, maximumFractionDigits: decimals },
      );
      return (value) => (typeof value === 'number' ? numbers.format(value) : String(value));
    }
    case 'date': {
      const dates =
        locale === undefined
          ? undefined
          : new Intl.DateTimeFormat(locale, {
              day: 'numeric',
              month: 'short',
              year: 'numeric',
              timeZone: 'UTC',
            });
      return (value) => {
        const match = ISO_DATE.exec(String(value));
        if (!match) return String(value);
        const [, year, month, day] = match.map(Number) as [number, number, number, number];
        if (dates) return dates.format(Date.UTC(year, month - 1, day));
        return `${day} ${MONTHS[month - 1]} ${year}`;
      };
    }
    case 'status': {
      const labels = new Map(column.choices?.map((choice) => [choice.value, choice.label ?? choice.value]));
      return (value) => labels.get(String(value)) ?? String(value);
    }
    default:
      return String;
  }
}
