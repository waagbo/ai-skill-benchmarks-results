/** Headings, rows and nested tables. */
import { element, icon } from './dom.js';
import { formatValue, optionOf } from './format.js';
import { sortRows, toText, valueOf } from './query.js';
import type { Column, NestedTable, Sort } from './types.js';

const COLORS = ['#8a94a6', '#8b5cf6', '#2b7de9', '#1a9e5c', '#e2621b', '#c2255c', '#0c8599', '#946200'];

/** One table, at any level. */
export interface TableConfig {
  columns: readonly Column[];
  nested: NestedTable | null;
  rowKey: string;
}

/** Which rows are open and how each nested table is sorted. Survives rendering again. */
export interface TreeState {
  open: Set<string>;
  sort: Map<string, Sort>;
}

export interface RowContext {
  path: string;
  row: object;
  level: number;
  config: TableConfig;
  /** What the row is called, for the names of its button and nested table. */
  name: string;
}

export interface NestedContext {
  path: string;
  level: number;
  rows: readonly object[];
  config: TableConfig;
  state: TreeState;
}

export const rowContexts = new WeakMap<Element, RowContext>();
export const nestedContexts = new WeakMap<Element, NestedContext>();

const generatedKeys = new WeakMap<object, string>();
let generated = 0;

/** Identifies a row among its siblings. Rows without the key property are told apart as objects. */
export function keyOf(row: object, rowKey: string): string {
  const value = toText(valueOf(row, rowKey));
  if (value !== null) return value;
  let key = generatedKeys.get(row);
  if (key === undefined) {
    key = `\u0000${++generated}`;
    generatedKeys.set(row, key);
  }
  return key;
}

export function pathOf(parent: string, row: object, rowKey: string): string {
  return `${parent}\u001f${keyOf(row, rowKey)}`;
}

export function childrenOf(row: object, config: TableConfig): readonly object[] {
  if (!config.nested) return [];
  const children = valueOf(row, config.nested.field);
  return Array.isArray(children) ? (children as object[]) : [];
}

export function configOf(nested: NestedTable): TableConfig {
  return { columns: nested.columns, nested: nested.nested ?? null, rowKey: nested.rowKey ?? 'id' };
}

export function headerRow(config: TableConfig, level: number): HTMLTableRowElement {
  const row = element('tr');
  if (config.nested) row.append(element('th', { class: 'open-column', scope: 'col' }, element('span', { class: 'sr-only' }, 'Details')));
  for (const column of config.columns) {
    const sortable = column.sortable !== false;
    const title = element('div', { class: 'heading' });
    if (sortable) {
      title.append(element('button', { type: 'button', class: 'sort', 'data-testid': 'sort-button' }, column.header, icon('sort')));
    } else {
      title.append(element('span', {}, column.header));
    }
    if (level === 0 && column.filterable !== false) {
      title.append(
        element(
          'button',
          {
            type: 'button',
            class: 'filter',
            'data-testid': 'filter-button',
            'aria-haspopup': 'dialog',
            'aria-expanded': 'false',
            'aria-label': `Filter ${column.header}`,
          },
          icon('filter'),
        ),
      );
    }
    const cell = element(
      'th',
      {
        scope: 'col',
        part: 'header',
        class: column.type === 'number' ? 'number' : null,
        'data-testid': 'header',
        'data-field': column.field,
        'data-level': level,
        'aria-label': column.header,
      },
      title,
    );
    if (column.width) cell.style.width = column.width;
    row.append(cell);
  }
  return row;
}

/** Shows the sort order in the headings. */
export function showSort(header: HTMLTableRowElement, sort: Sort | null): void {
  for (const cell of header.querySelectorAll<HTMLElement>('th[data-field]')) {
    const direction = sort && sort.field === cell.dataset['field'] ? sort.direction : null;
    const name = direction === 'asc' ? 'ascending' : direction === 'desc' ? 'descending' : null;
    if (cell.getAttribute('aria-sort') === name) continue;
    if (name) cell.setAttribute('aria-sort', name);
    else cell.removeAttribute('aria-sort');
    cell.querySelector('.sort .icon')?.replaceWith(icon(name ?? 'sort'));
  }
}

/** Ascending, then descending, then the original order. */
export function nextSort(current: Sort | null, field: string): Sort | null {
  if (current?.field !== field) return { field, direction: 'asc' };
  return current.direction === 'asc' ? { field, direction: 'desc' } : null;
}

function cellContent(column: Column, value: unknown): Node {
  const text = formatValue(column, value);
  if (column.type !== 'status' || toText(value) === null) return document.createTextNode(text);
  const option = optionOf(column, String(value));
  const index = column.options?.findIndex(candidate => candidate.value === option.value) ?? -1;
  const dot = element('span', { class: 'dot', 'aria-hidden': 'true' });
  dot.style.background = option.color ?? COLORS[(index < 0 ? 0 : index) % COLORS.length]!;
  return element('span', { class: 'status' }, dot, text);
}

export function dataRow(row: object, config: TableConfig, level: number, path: string, state: TreeState): HTMLTableRowElement {
  const key = toText(valueOf(row, config.rowKey));
  const node = element('tr', { part: 'row', 'data-testid': 'row', 'data-level': level, 'data-row-id': key });
  const first = config.columns[0];
  const name = key ?? (first ? formatValue(first, valueOf(row, first.field)) : 'this row');

  if (config.nested) {
    const cell = element('td', { class: 'open-column' });
    if (childrenOf(row, config).length > 0) {
      const open = state.open.has(path);
      const what = config.nested.label ?? 'Details';
      cell.append(
        element(
          'button',
          {
            type: 'button',
            class: 'open',
            'data-testid': 'open-button',
            'aria-expanded': String(open),
            'aria-label': `${what} of ${name}`,
          },
          icon(open ? 'open' : 'closed'),
        ),
      );
    }
    node.append(cell);
  }

  config.columns.forEach((column, index) => {
    const value = valueOf(row, column.field);
    // The first column names the row for screen readers.
    const cell = element(index === 0 ? 'th' : 'td', {
      scope: index === 0 ? 'row' : null,
      part: 'cell',
      class: column.type === 'number' ? 'number' : null,
      'data-testid': 'cell',
      'data-field': column.field,
    });
    cell.append(cellContent(column, value));
    node.append(cell);
  });

  rowContexts.set(node, { path, row, level, config, name });
  return node;
}

export function columnCount(config: TableConfig): number {
  return config.columns.length + (config.nested ? 1 : 0);
}

/** The row below an open row, holding its nested table. */
export function detailRow(parent: RowContext, state: TreeState): HTMLTableRowElement {
  const nested = parent.config.nested!;
  const config = configOf(nested);
  const level = parent.level + 1;
  const name = `${nested.label ?? 'Details'} of ${parent.name}`;

  const header = headerRow(config, level);
  const sort = state.sort.get(parent.path) ?? null;
  showSort(header, sort);
  const table = element('table', { 'aria-label': name }, element('thead', {}, header), element('tbody'));
  const context: NestedContext = { path: parent.path, level, rows: childrenOf(parent.row, parent.config), config, state };
  nestedContexts.set(table, context);
  fillNested(table, context);

  const cell = element('td', { colspan: columnCount(parent.config) }, element('div', { class: 'nested' }, element('div', { class: 'frame' }, table)));
  return element('tr', { class: 'detail' }, cell);
}

/** (Re)builds the rows of a nested table in its current sort order. */
export function fillNested(table: HTMLTableElement, context: NestedContext): void {
  const { config, level, path, state } = context;
  const rows: HTMLTableRowElement[] = [];
  for (const row of sortRows(context.rows, config.columns, state.sort.get(path) ?? null)) {
    const childPath = pathOf(path, row, config.rowKey);
    const node = dataRow(row, config, level, childPath, state);
    rows.push(node);
    if (state.open.has(childPath) && childrenOf(row, config).length > 0) {
      rows.push(detailRow(rowContexts.get(node)!, state));
    }
  }
  table.tBodies[0]!.replaceChildren(...rows);
}
