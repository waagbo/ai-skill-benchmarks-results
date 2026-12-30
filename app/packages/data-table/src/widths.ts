/**
 * Column widths that fit all values, not only the rows that happen to be rendered.
 * Without them the columns would jump around while scrolling and paging.
 */
import type { Column } from './types.ts';
import { choicesOf, formatDate, formatNumber, isEmpty, numberValue, valueOf } from './values.ts';

const CELL_PADDING = 24;
/** The sort and filter buttons of a heading. */
const HEADING_CONTROLS = 56;
const STATUS_DOT = 16;
const MAX_WIDTH = 360;
const SLACK = 6;

export type Measure = (text: string, bold: boolean) => number;

export function textMeasure(element: Element): Measure {
  const context = document.createElement('canvas').getContext('2d');
  const style = getComputedStyle(element);
  const size = style.fontSize || '14px';
  const family = style.fontFamily || 'sans-serif';
  return (text, bold) => {
    if (!context) return text.length * 8;
    context.font = `${bold ? 600 : 400} ${size} ${family}`;
    return context.measureText(text).width;
  };
}

/** The texts that are likely to be the widest of a column. */
function samples(column: Column, rows: ReadonlyArray<object>): string[] {
  const { field, type } = column;
  if (type === 'date') return [formatDate('2000-05-30')];
  if (type === 'status' && column.choices) return choicesOf(column).map((choice) => choice.label ?? choice.value);
  if (type === 'number') {
    let low = 0;
    let high = 0;
    for (const row of rows) {
      const number = numberValue(valueOf(row, field));
      if (number === null) continue;
      if (number < low) low = number;
      if (number > high) high = number;
    }
    return [formatNumber(low, column.decimals), formatNumber(high, column.decimals)];
  }
  let longest = '';
  for (const row of rows) {
    const value = valueOf(row, field);
    if (isEmpty(value)) continue;
    const text = String(value);
    if (text.length > longest.length) longest = text;
  }
  return [longest];
}

/** The width each column needs, in pixels. */
export function neededWidths(columns: ReadonlyArray<Column>, rows: ReadonlyArray<object>, measure: Measure): number[] {
  return columns.map((column) => {
    const heading = measure(column.header, true) + HEADING_CONTROLS;
    const dot = column.type === 'status' ? STATUS_DOT : 0;
    const content = Math.max(0, ...samples(column, rows).map((text) => measure(text, false) + dot));
    return Math.ceil(Math.min(MAX_WIDTH, Math.max(heading, content) + CELL_PADDING + SLACK));
  });
}

/** Shares the space that is left over in proportion to what the columns need. */
export function spreadWidths(needed: ReadonlyArray<number>, available: number): number[] {
  const sum = needed.reduce((total, width) => total + width, 0);
  if (sum === 0 || sum >= available) return [...needed];
  const widths = needed.map((width) => Math.floor((width * available) / sum));
  const last = widths.length - 1;
  widths[last] = (widths[last] ?? 0) + Math.floor(available - widths.reduce((total, width) => total + width, 0));
  return widths;
}
