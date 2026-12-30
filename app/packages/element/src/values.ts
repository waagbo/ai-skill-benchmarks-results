import type { Choice, Column, Row } from './types.ts';

export const valueOf = (row: Row, field: string): unknown => (row as Record<string, unknown>)[field];

/** An Empty value: the row has nothing in the column. */
export const isEmpty = (value: unknown): boolean => value === null || value === undefined || value === '';

/** The calendar date a value starts with, year-month-day, without any time of day. Nothing when it is not so written. */
export const dayOf = (value: unknown): string | undefined => /^\d{4}-\d{2}-\d{2}/.exec(String(value))?.[0];

/** The Choice of a status column that a value is, if it is one of them. */
export const choiceOf = (column: Column, value: unknown): Choice | undefined =>
  column.choices?.find((choice) => choice.value === String(value));
