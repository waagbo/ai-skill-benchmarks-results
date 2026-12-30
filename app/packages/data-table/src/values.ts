/** How the table reads a value from a row, and when it counts as empty. */
import type { Choice, Column, Row } from './types.ts';

export function fieldOf(row: Row, field: string): unknown {
  return (row as Record<string, unknown>)[field];
}

/** The day of a date value as `yyyy-mm-dd`, or `null` when the value is not a date. */
export function dayOf(value: unknown): string | null {
  if (value instanceof Date) {
    return Number.isNaN(value.getTime()) ? null : value.toISOString().slice(0, 10);
  }
  if (typeof value !== 'string') return null;
  const match = /^\d{4}-\d{2}-\d{2}/.exec(value);
  return match ? match[0] : null;
}

/** The number of a number value, or `null` when the value is not a number. */
export function numberOf(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const number = Number(value);
  return Number.isNaN(number) ? null : number;
}

export function textOf(value: unknown): string {
  return value === null || value === undefined ? '' : String(value);
}

export function choiceOf(choice: string | Choice): Choice {
  return typeof choice === 'string' ? { value: choice } : choice;
}

/** The choices of a status column: the declared ones, or else the values in the rows. */
export function choicesOf(column: Column, rows: readonly Row[]): Choice[] {
  if (column.choices) return column.choices.map(choiceOf);
  const values = new Set<string>();
  for (const row of rows) {
    const value = textOf(fieldOf(row, column.field));
    if (value !== '') values.add(value);
  }
  return [...values].map((value) => ({ value }));
}
