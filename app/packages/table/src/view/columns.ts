import { createFormatter, valueOf, type Formatter } from '../model/format.js';
import type { Column, Row } from '../types.js';
import { el } from './dom.js';

/** A column with what is needed to draw it. */
export interface ViewColumn {
  column: Column;
  format: Formatter;
  /** Colours of a status column by value. */
  colors: Map<string, string>;
  /** Width in pixels that fits the heading and the values. */
  width: number;
}

const CHARACTER = 7.6;
const CELL_PADDING = 32;
const HEADING_BUTTONS = 64;
const DOT = 14;
const SAMPLE = 100;

export function viewColumns(columns: readonly Column[], rows: readonly Row[], locale?: string): ViewColumn[] {
  const sample = rows.slice(0, SAMPLE);
  return columns.map((column) => {
    const format = createFormatter(column, locale);
    const longest = sample.reduce((max, row) => Math.max(max, format(valueOf(row, column.field)).length), 0);
    const dot = column.type === 'status' ? DOT : 0;
    return {
      column,
      format,
      colors: new Map(
        column.choices?.flatMap((choice) => (choice.color ? [[choice.value, choice.color]] : [])),
      ),
      width: Math.ceil(
        Math.max(
          column.header.length * CHARACTER + HEADING_BUTTONS,
          Math.min(longest, 40) * CHARACTER + dot,
        ) + CELL_PADDING,
      ),
    };
  });
}

/** Widths are fixed by the columns, so that they stay put when the rows change. */
export function colgroup(columns: readonly ViewColumn[], openColumn: boolean): HTMLTableColElement[] {
  const widths = columns.map((column) => column.width);
  if (openColumn) widths.unshift(52);
  return widths.map((width) => {
    const col = el('col');
    col.style.width = `${width}px`;
    return col;
  });
}
