import type { Column, NestedTable, Row } from '../types.js';
import { isEmpty, valueOf } from './format.js';

// Between two values, so that a search never matches across them. Nobody types it.
const SEPARATOR = '\u0000';

export const normalize = (text: string) => text.replaceAll(SEPARATOR, '').trim().toLowerCase();

/** The text of a row and of everything nested under it, one value after the other. */
function collect(row: Row, columns: readonly Column[], nested: NestedTable | undefined, into: string[]) {
  for (const column of columns) {
    if ((column.type ?? 'text') !== 'text') continue;
    const value = valueOf(row, column.field);
    if (!isEmpty(value)) into.push(String(value).toLowerCase());
  }
  if (!nested) return;
  const children = valueOf(row, nested.field);
  if (!Array.isArray(children)) return;
  for (const child of children as Row[]) collect(child, nested.columns, nested.nested, into);
}

/**
 * Returns a function that, for a search text, gives a test by row index; undefined when every row matches.
 * The text of the rows is gathered at the first search and kept.
 */
export function createSearch(rows: readonly Row[], columns: readonly Column[], nested?: NestedTable) {
  let texts: string[] | undefined;

  return (search: string): ((index: number) => boolean) | undefined => {
    const needle = normalize(search);
    if (needle === '') return undefined;
    const index = (texts ??= rows.map((row) => {
      const values: string[] = [];
      collect(row, columns, nested, values);
      return values.join(SEPARATOR);
    }));
    return (row) => (index[row] as string).includes(needle);
  };
}
