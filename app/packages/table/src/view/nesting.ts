import { valueOf, isEmpty } from '../model/format.js';
import { createSorter, nextSort } from '../model/sort.js';
import type { NestedTable, Row, SortEntry } from '../types.js';
import { viewColumns, type ViewColumn } from './columns.js';
import { el } from './dom.js';
import { createHeader } from './header.js';
import { icon, setIcon } from './icons.js';
import { createRow } from './row.js';

/** Heights used to guess what is open before it is drawn. */
const NESTED_ROW = 35;
const NESTED_PADDING = 26;

/** What the user has opened and sorted below the main table. Outlives the elements that show it. */
export interface NestingState {
  open: Set<string>;
  sorts: Map<string, SortEntry[]>;
}

export const createNestingState = (): NestingState => ({ open: new Set(), sorts: new Map() });

export interface NestingOptions {
  state: NestingState;
  rowKey: string;
  locale: string | undefined;
  /** Something opened, closed or was sorted, so heights have changed. */
  changed(): void;
}

// Rows without an id are told apart by identity.
const unnamed = new WeakMap<Row, number>();
let unnamedCount = 0;

/** Draws the open buttons and nested tables for one set of column definitions. */
export function createNesting(nested: NestedTable, options: NestingOptions) {
  const { state, rowKey, locale, changed } = options;
  const details = new WeakMap<Row, HTMLTableRowElement>();

  const idOf = (row: Row): string => {
    const id = valueOf(row, rowKey);
    if (!isEmpty(id)) return String(id);
    let number = unnamed.get(row);
    if (number === undefined) unnamed.set(row, (number = ++unnamedCount));
    return `#${number}`;
  };

  const childrenOf = (row: Row, table: NestedTable): readonly Row[] => {
    const children = valueOf(row, table.field);
    return Array.isArray(children) ? (children as Row[]) : [];
  };

  /** The first cell of a row: a button when there is something below. */
  function openCell(row: Row, table: NestedTable, path: string[], toggled: () => void): HTMLTableCellElement {
    const cell = el('td', { class: 'open-cell' });
    if (childrenOf(row, table).length === 0) return cell;
    const key = JSON.stringify(path);
    const name = valueOf(row, rowKey);
    const picture = icon(state.open.has(key) ? 'open' : 'closed');
    const button = el(
      'button',
      {
        type: 'button',
        class: 'open',
        'data-testid': 'open-button',
        'aria-expanded': String(state.open.has(key)),
        'aria-label': isEmpty(name) ? table.label : `${table.label} of ${String(name)}`,
        part: 'open-button',
      },
      picture,
    );
    button.addEventListener('click', () => {
      const opening = !state.open.has(key);
      if (opening) state.open.add(key);
      else state.open.delete(key);
      button.setAttribute('aria-expanded', String(opening));
      setIcon(picture, opening ? 'open' : 'closed');
      toggled();
    });
    cell.append(button);
    return cell;
  }

  /** The row that holds the table of `row`'s children. */
  function detailRow(row: Row, table: NestedTable, path: string[], level: number, span: number) {
    const key = JSON.stringify(path);
    const rows = childrenOf(row, table);
    const view: ViewColumn[] = viewColumns(table.columns, rows, locale);
    const below = table.nested;
    const name = valueOf(row, rowKey);
    const body = el('tbody');
    const sorter = createSorter(rows, table.columns);

    const header = createHeader(view, level, below !== undefined, {
      sort: (field, adding) => {
        state.sorts.set(key, nextSort(state.sorts.get(key) ?? [], field, adding));
        arrange();
        changed();
      },
    });

    // The elements of each child are made once and then only moved.
    const lines = rows.map((child) => {
      const childPath = [...path, idOf(child)];
      let detail: HTMLTableRowElement | undefined;
      const openDetail = () =>
        below && state.open.has(JSON.stringify(childPath))
          ? (detail ??= detailRow(child, below, childPath, level + 1, below.columns.length + 1))
          : undefined;
      const tr = createRow(child, view, level, rowKey);
      if (below) {
        tr.prepend(
          openCell(child, below, childPath, () => {
            const opened = openDetail();
            if (opened) tr.after(opened);
            else detail?.remove();
            if (!opened) detail = undefined;
            changed();
          }),
        );
      }
      return { tr, openDetail };
    });

    function arrange(): void {
      const sort = state.sorts.get(key) ?? [];
      header.update(sort);
      body.replaceChildren(
        ...sorter(sort).flatMap((index) => {
          const line = lines[index];
          if (!line) return [];
          const detail = line.openDetail();
          return detail ? [line.tr, detail] : [line.tr];
        }),
      );
    }
    arrange();

    const label = isEmpty(name) ? table.label : `${table.label} of ${String(name)}`;
    const element = el(
      'table',
      { 'aria-label': label, part: 'nested-table' },
      el('thead', {}, header.row),
      body,
    );
    return el(
      'tr',
      { class: 'detail' },
      el('td', { colspan: span }, el('div', { class: 'nested' }, element)),
    );
  }

  function heightOf(row: Row, table: NestedTable, path: string[]): number {
    if (!state.open.has(JSON.stringify(path))) return 0;
    const children = childrenOf(row, table);
    const below = table.nested;
    return children.reduce(
      (sum, child) => sum + (below ? heightOf(child, below, [...path, idOf(child)]) : 0),
      NESTED_PADDING + NESTED_ROW * (children.length + 1),
    );
  }

  return {
    /** Adds the open button to a row of the main table. */
    decorate(tr: HTMLTableRowElement, row: Row): HTMLTableRowElement {
      tr.prepend(openCell(row, nested, [idOf(row)], changed));
      return tr;
    },
    openHeight: (row: Row) => heightOf(row, nested, [idOf(row)]),
    detail(row: Row, span: number): HTMLTableRowElement | undefined {
      if (!state.open.has(JSON.stringify([idOf(row)])) || childrenOf(row, nested).length === 0) {
        details.delete(row);
        return undefined;
      }
      let found = details.get(row);
      if (!found) details.set(row, (found = detailRow(row, nested, [idOf(row)], 1, span)));
      return found;
    },
  };
}
