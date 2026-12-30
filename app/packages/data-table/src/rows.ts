// The DOM of column headings and rows, for the main table and the nested ones.
import { h, icon } from './dom.ts';
import { formatValue, MISSING } from './format.ts';
import { value } from './query.ts';
import type { Column } from './types.ts';

const DEFAULT_WIDTH = { text: 180, number: 130, date: 140, status: 140 };
export const EXPANDER_WIDTH = 48;

export const width = (column: Column) => column.width ?? DEFAULT_WIDTH[column.type ?? 'text'];

/** `sized` gives columns without a width a default one. Without it, they share the space. */
export function colgroup(columns: Column[], expander: boolean, sized: boolean): HTMLElement {
  const group = h('colgroup');
  if (expander) group.append(column(EXPANDER_WIDTH));
  for (const c of columns) group.append(column(sized ? width(c) : c.width));
  return group;
}

function column(pixels: number | undefined): HTMLElement {
  const col = h('col');
  if (pixels) col.style.width = `${pixels}px`;
  return col;
}

/** The text of a cell, with the dot of a status. */
function content(row: object, column: Column, locale: string | undefined): (Node | string)[] {
  const raw = value(row, column.field);
  const text = formatValue(raw, column, locale);
  if (column.type !== 'status' || text === MISSING) return [text];
  const color = column.choices?.find(c => c.value === raw)?.color ?? 'grey';
  return [h('span', { class: `dot color-${color}`, 'aria-hidden': 'true' }), text];
}

export interface RowSettings {
  columns: Column[];
  level: number;
  locale: string | undefined;
  /** Whether the table has a column for open buttons. */
  expander: boolean;
  /** Undefined when the row has nothing below it. */
  open: boolean | undefined;
}

export function dataRow(row: object, settings: RowSettings): HTMLTableRowElement {
  const { columns, level, locale, expander, open } = settings;
  const id = value(row, 'id');
  const tr = h('tr', { 'data-testid': 'row', 'data-level': level, 'data-row-id': id === undefined || id === null ? undefined : String(id) });
  if (expander) {
    const td = h('td', { class: 'expander' });
    if (open !== undefined) {
      const first = columns[0] ? formatValue(value(row, columns[0].field), columns[0], locale) : '';
      const button = h('button', { type: 'button', 'data-testid': 'open-button', 'aria-label': `Details of ${first}` });
      setOpen(button, open);
      td.append(button);
    }
    tr.append(td);
  }
  for (const c of columns) {
    tr.append(h('td', { 'data-testid': 'cell', 'data-field': c.field, class: `type-${c.type ?? 'text'}` }, ...content(row, c, locale)));
  }
  return tr;
}

export function setOpen(button: Element, open: boolean): void {
  button.setAttribute('aria-expanded', String(open));
  button.replaceChildren(icon(open ? 'down' : 'right'));
}
