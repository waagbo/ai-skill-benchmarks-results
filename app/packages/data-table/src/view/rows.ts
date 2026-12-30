/** Data rows and the nested tables that they open. */
import { sortRows } from '../engine.ts';
import { rowName, formatValue } from '../format.ts';
import { nextSort } from '../query.ts';
import type { Column, NestedTable, Row, Sort } from '../types.ts';
import { choiceOf, fieldOf, textOf } from '../values.ts';
import { h, icon } from './dom.ts';
import { createHeader } from './header.ts';

/** What the rows of one table have in common. */
export interface TableSpec {
  columns: readonly Column[];
  rowId: string;
  nested?: NestedTable;
}

/** What all rows of one `<data-table>` share. The state survives when rows are drawn again. */
export interface RowContext {
  openRows: Set<string>;
  /** The sort order of each open nested table, by the key of the row that it is in. */
  nestedSorts: Map<string, Sort>;
  /** Called when a row or a nested table changes its height. */
  onResize: () => void;
}

/** A row, together with the row below it that holds its nested table. */
export interface RowGroup {
  row: HTMLTableRowElement;
  detail?: HTMLTableRowElement;
}

const objectKeys = new WeakMap<Row, number>();
let objects = 0;
let details = 0;

function keyOf(row: Row, rowId: string, parentKey: string): string {
  const id = fieldOf(row, rowId);
  if (id !== undefined && id !== null) return `${parentKey}/${String(id)}`;
  let serial = objectKeys.get(row);
  if (serial === undefined) objectKeys.set(row, (serial = ++objects));
  return `${parentKey}/#${serial}`;
}

function nestedRowsOf(row: Row, nested: NestedTable | undefined): readonly Row[] {
  const rows = nested && fieldOf(row, nested.field);
  return Array.isArray(rows) ? (rows as Row[]) : [];
}

/** Whether a row of the main table shows its nested table. */
export function isOpen(row: Row, table: TableSpec, context: RowContext): boolean {
  return context.openRows.has(keyOf(row, table.rowId, '')) && nestedRowsOf(row, table.nested).length > 0;
}

export function createCell(column: Column, value: unknown, tag: 'td' | 'th' = 'td'): HTMLTableCellElement {
  const cell = h(tag, {
    class: column.type === 'number' ? 'number' : undefined,
    scope: tag === 'th' ? 'row' : undefined,
    'data-testid': 'cell',
    'data-field': column.field,
  });
  const text = formatValue(column, value);
  if (text === null) {
    cell.append(h('span', { class: 'none', role: 'img', 'aria-label': 'No value' }, '–'));
  } else if (column.type === 'status') {
    const choice = column.choices?.map(choiceOf).find((candidate) => candidate.value === textOf(value));
    const dot = h('span', { class: `dot ${choice?.color ?? 'grey'}`, 'aria-hidden': 'true' });
    cell.append(h('span', { class: 'status' }, dot, text));
  } else {
    cell.append(text);
  }
  return cell;
}

export function createRow(
  row: Row,
  table: TableSpec,
  level: number,
  parentKey: string,
  context: RowContext,
): RowGroup {
  const key = keyOf(row, table.rowId, parentKey);
  const id = fieldOf(row, table.rowId);
  const element = h('tr', {
    'data-testid': 'row',
    'data-level': level,
    'data-row-id': id === undefined || id === null ? undefined : String(id),
  });
  const group: RowGroup = { row: element };

  const { nested } = table;
  if (nested) {
    const expander = h('td', { class: 'expander' });
    element.append(expander);

    if (nestedRowsOf(row, nested).length > 0) {
      const name = `${nested.label ?? 'Details'} of ${rowName(row, table.columns)}`;
      const button = h(
        'button',
        { type: 'button', class: 'open', 'data-testid': 'open-button', 'aria-label': name },
        icon('closed'),
      );
      expander.append(button);

      const show = (open: boolean) => {
        button.setAttribute('aria-expanded', String(open));
        button.replaceChildren(icon(open ? 'open' : 'closed'));
        if (open) {
          group.detail = createDetail(row, table, nested, level + 1, key, name, context);
          button.setAttribute('aria-controls', group.detail.id);
          if (element.parentNode) element.after(group.detail);
        } else {
          button.removeAttribute('aria-controls');
          group.detail?.remove();
          group.detail = undefined;
        }
      };
      show(context.openRows.has(key));
      button.addEventListener('click', () => {
        const open = !context.openRows.has(key);
        if (open) context.openRows.add(key);
        else context.openRows.delete(key);
        show(open);
        context.onResize();
      });
    }
  }

  table.columns.forEach((column, index) => {
    element.append(createCell(column, fieldOf(row, column.field), index === 0 ? 'th' : 'td'));
  });
  return group;
}

export function nodesOf(group: RowGroup): HTMLTableRowElement[] {
  return group.detail ? [group.row, group.detail] : [group.row];
}

function createDetail(
  parent: Row,
  parentTable: TableSpec,
  nested: NestedTable,
  level: number,
  parentKey: string,
  name: string,
  context: RowContext,
): HTMLTableRowElement {
  const table: TableSpec = { columns: nested.columns, rowId: nested.rowId ?? 'id', nested: nested.nested };
  const rows = nestedRowsOf(parent, nested);
  const body = h('tbody');

  const draw = () => {
    const sort = context.nestedSorts.get(parentKey) ?? null;
    header.update(sort);
    const sorted = sortRows(rows, table.columns, sort);
    body.replaceChildren(
      ...sorted.flatMap((row) => nodesOf(createRow(row, table, level, parentKey, context))),
    );
  };

  const header = createHeader(table.columns, {
    level,
    expander: Boolean(table.nested),
    onSort(field) {
      const sort = nextSort(context.nestedSorts.get(parentKey) ?? null, field);
      if (sort) context.nestedSorts.set(parentKey, sort);
      else context.nestedSorts.delete(parentKey);
      draw();
      context.onResize();
    },
  });
  draw();

  const columns = parentTable.columns.length + 1;
  return h(
    'tr',
    { class: 'detail', id: `detail-${++details}` },
    h(
      'td',
      { colspan: columns },
      h(
        'div',
        { class: 'nest' },
        h('table', {}, h('caption', { class: 'sr-only' }, name), h('thead', {}, header.row), body),
      ),
    ),
  );
}
