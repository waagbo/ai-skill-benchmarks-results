import type { Column, Filter, Row } from '../types.js';
import { dateOf, isEmpty, valueOf } from './format.js';
import { normalize } from './search.js';

/** A test of one value. It never sees an empty one. */
function matcher(filter: Filter): (value: unknown) => boolean {
  switch (filter.type) {
    case 'text': {
      const needle = normalize(filter.text);
      return (value) => String(value).toLowerCase().includes(needle);
    }
    case 'choices': {
      const values = new Set(filter.values);
      return (value) => values.has(String(value));
    }
    case 'range': {
      const { from, to } = filter;
      // Numbers compare by size; dates are YYYY-MM-DD, so their text compares by time.
      const read = typeof (from ?? to) === 'number' ? Number : dateOf;
      return (value) => {
        const at = read(value);
        return (from === null || at >= from) && (to === null || at <= to);
      };
    }
  }
}

/** Returns a function that, for the filters, gives a test by row index; undefined without filters. */
export function createFilter(rows: readonly Row[], columns: readonly Column[]) {
  return (filters: readonly Filter[]): ((index: number) => boolean) | undefined => {
    const tests = filters
      .filter((filter) => columns.some((column) => column.field === filter.field))
      .map((filter) => ({ field: filter.field, matches: matcher(filter) }));
    if (tests.length === 0) return undefined;
    return (index) =>
      tests.every(({ field, matches }) => {
        const value = valueOf(rows[index] as Row, field);
        return !isEmpty(value) && matches(value);
      });
  };
}
