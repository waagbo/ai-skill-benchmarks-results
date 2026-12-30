// A row with its open button, and the nested table that it opens to, at any level.
import { h } from './dom.ts';
import { formatValue } from './format.ts';
import { headerRow, showSort } from './headers.ts';
import type { RowState, RowStates } from './open-state.ts';
import { children, knownSort, sortRows, value } from './query.ts';
import { colgroup, dataRow, setOpen } from './rows.ts';
import type { NestedTable, Column } from './types.ts';
import { clickSort } from './view.ts';

export interface TableLevel {
  columns: Column[];
  nested: NestedTable | undefined;
  level: number;
  states: RowStates;
}

export interface Context {
  locale: string | undefined;
  /** A row opened or closed, or rows moved: the height of the table is different. */
  resized(): void;
}

/** One row of a table, and the row below it that holds its nested table while it is open. */
export interface Entry {
  row: HTMLTableRowElement;
  detail: HTMLTableRowElement | undefined;
}

export function entry(data: object, table: TableLevel, context: Context): Entry {
  const { columns, nested, level, states } = table;
  const below = children(data, nested);
  const opened = below.length ? !!states.of(data)?.open : undefined;
  const result: Entry = {
    row: dataRow(data, { columns, level, locale: context.locale, expander: !!nested, open: opened }),
    detail: undefined,
  };
  if (opened === undefined) return result;
  const draw = () => detailRow(data, below, table, states.of(data)!, context);
  if (opened) result.detail = draw();
  const button = result.row.querySelector('button')!;
  button.addEventListener('click', () => {
    // By what this row shows: two rows with one id share their state.
    const open = !result.detail;
    const state = states.of(data) ?? states.add(data);
    state.open = open;
    setOpen(button, open);
    result.detail?.remove();
    result.detail = open ? draw() : undefined;
    if (result.detail) result.row.after(result.detail);
    context.resized();
  });
  return result;
}

export const nodes = ({ row, detail }: Entry): HTMLTableRowElement[] => (detail ? [row, detail] : [row]);

function detailRow(parent: object, below: object[], outer: TableLevel, state: RowState, context: Context): HTMLTableRowElement {
  const { columns, label, nested, field } = outer.nested!;
  const inner: TableLevel = { columns, nested, level: outer.level + 1, states: state.rows };
  const expander = !!nested;
  const tbody = h('tbody');
  const entries = new Map<object, Entry>();
  // Moves the rows into the sort order, without drawing them again.
  const place = () => {
    for (const data of sortRows(below, columns, state.sort)) {
      let found = entries.get(data);
      if (!found) entries.set(data, (found = entry(data, inner, context)));
      tbody.append(...nodes(found));
    }
  };
  const headings = headerRow(columns, inner.level, expander, {
    sort: (column, add) => {
      state.sort = clickSort(knownSort(state.sort, columns), column, add);
      showSort(headings, columns, state.sort);
      place();
      context.resized();
    },
  });
  showSort(headings, columns, state.sort);
  place();
  const first = outer.columns[0];
  const name = first ? ` of ${formatValue(value(parent, first.field), first, context.locale)}` : '';
  const table = h(
    'table',
    { 'aria-label': `${label ?? field}${name}`, 'data-level': inner.level },
    colgroup(columns, expander, false),
    h('thead', {}, headings),
    tbody,
  );
  const cell = h('td', { colspan: outer.columns.length + 1 }, h('div', { class: 'nested' }, table));
  return h('tr', { class: 'detail' }, cell);
}
