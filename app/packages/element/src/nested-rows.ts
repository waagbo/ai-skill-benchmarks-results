// The rows of every level, and what lies under them: the button that opens a row, the Nested table it then shows,
// which rows are open and how each Nested table is sorted.
import { formatValue } from './format.ts';
import { sortRows, type SortedColumn } from './query.ts';
import { describeSortOrder, headingCell, nextSortOrder, showSortOrder } from './sort-header.ts';
import type { Column, NestedTable, Row } from './types.ts';
import { isEmpty, valueOf } from './values.ts';

const MAX_LEVEL = 2;

const CHEVRON =
  '<svg aria-hidden="true" viewBox="0 0 8 12" width="8" height="12">' +
  '<path d="M2 2l4 4-4 4" fill="none" stroke="currentColor" stroke-width="2"/></svg>';

/** An Open row: the Sort order of the Nested table under it, and the open rows in that table. */
interface OpenRow {
  sort: readonly SortedColumn[];
  open: OpenRows;
}

/** The open rows of one table, by what identifies each. */
type OpenRows = Map<unknown, OpenRow>;

/** A table of any level: its columns, what lies under its rows and which of them are open. */
interface Level {
  level: number;
  columns: readonly Column[];
  nested: NestedTable | undefined;
  open: OpenRows;
  /** What identifies the rows that this table is nested under, outermost first. */
  path: readonly unknown[];
}

/** A button in the rows: which one it is, to find it again in rows drawn anew, and what a click does. */
interface Control {
  path: readonly unknown[];
  name: string;
  click(add: boolean): void;
}

/** What the rows need from the table they are in. */
export interface NestedRowsOptions {
  /** The main table. */
  table: HTMLTableElement;
  rowId(): string;
  locale(): string | undefined;
  cell(row: Row, column: Column): HTMLTableCellElement;
  /** A number of the table's own, such as a place in a Sort order. */
  count(count: number): string;
  announce(text: string): void;
}

/** The cell above the open buttons. */
export function openerHeading(): HTMLTableCellElement {
  const cell = document.createElement('th');
  cell.scope = 'col';
  cell.className = 'opener';
  const text = document.createElement('span');
  text.className = 'unseen';
  text.textContent = 'Details';
  cell.append(text);
  return cell;
}

export function createNestedRows(options: NestedRowsOptions) {
  const open: OpenRows = new Map();
  const controls = new WeakMap<Element, Control>();

  /** The row, and under it the row with its Nested table when it is open. The list is kept as the row opens and closes. */
  function rowElements(row: Row, at: Level): HTMLTableRowElement[] {
    const element = document.createElement('tr');
    element.dataset.testid = 'row';
    element.dataset.level = String(at.level);
    const id = valueOf(row, options.rowId());
    if (!isEmpty(id)) element.dataset.rowId = String(id);
    element.append(...at.columns.map((column) => options.cell(row, column)));
    const elements = [element];
    const { nested } = at;
    if (!nested) return elements;

    const opener = element.insertCell(0);
    opener.className = 'opener';
    const below = valueOf(row, nested.field);
    if (!Array.isArray(below) || !below.length) return elements;

    // Without an id, the row object identifies the row.
    const key = isEmpty(id) ? row : String(id);
    const path = [...at.path, key];
    const first = at.columns[0];
    const name = first ? `${first.header} ${formatValue(valueOf(row, first.field), first, options.locale())}` : 'Row';
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'open';
    button.dataset.testid = 'open-button';
    button.setAttribute('aria-label', `Details of ${name}`);
    button.innerHTML = CHEVRON;
    opener.append(button);

    const show = (state: OpenRow) => {
      const detail = document.createElement('tr');
      detail.className = 'detail';
      // Part of the row above it, so it counts as that row.
      const index = element.getAttribute('aria-rowindex');
      if (index) detail.setAttribute('aria-rowindex', index);
      const cell = detail.insertCell();
      cell.colSpan = element.cells.length;
      const frame = document.createElement('div');
      frame.className = 'nested';
      frame.append(nestedTable(below as Row[], nested, at.level + 1, state, name, path));
      cell.append(frame);
      elements.push(detail);
    };
    const opened = at.open.get(key);
    button.setAttribute('aria-expanded', String(Boolean(opened)));
    if (opened) show(opened);

    controls.set(button, {
      path,
      name: 'open',
      click: () => {
        const closing = at.open.delete(key);
        if (closing) elements.pop()?.remove();
        else {
          const state: OpenRow = { sort: [], open: new Map() };
          at.open.set(key, state);
          show(state);
          element.after(elements[1]!);
        }
        button.setAttribute('aria-expanded', String(!closing));
      },
    });
    return elements;
  }

  function nestedTable(
    rows: readonly Row[],
    { columns, nested }: NestedTable,
    level: number,
    state: OpenRow,
    name: string,
    path: readonly unknown[],
  ): HTMLTableElement {
    const at: Level = { level, columns, nested: level < MAX_LEVEL ? nested : undefined, open: state.open, path };
    const table = document.createElement('table');
    table.setAttribute('aria-label', name);
    const head = table.createTHead().insertRow();
    if (at.nested) head.append(openerHeading());
    head.append(...columns.map((column) => headingCell(column, level)));
    const body = table.createTBody();
    const lines = new Map(rows.map((row) => [row, rowElements(row, at)]));

    /** Puts the rows in the Sort order. Those already there are moved, with what is open under them. */
    const arrange = () => {
      body.append(...sortRows(rows, columns, state.sort).flatMap((row) => lines.get(row)!));
      showSortOrder(head, columns, state.sort, options.count);
    };
    for (const column of columns) {
      const button = [...head.cells].find((cell) => cell.dataset.field === column.field)!.querySelector('button')!;
      controls.set(button, {
        path,
        name: `sort ${column.field}`,
        click: (add) => {
          state.sort = nextSortOrder(state.sort, column.field, add);
          arrange();
          options.announce(`${describeSortOrder(state.sort, columns)} in ${name}`);
        },
      });
    }
    arrange();
    return table;
  }

  return {
    /** A row of the main table and what is open under it. `number` counts from 1 through all matching rows. */
    draw(row: Row, number: number, columns: readonly Column[], nested: NestedTable | undefined): HTMLTableRowElement[] {
      const elements = rowElements(row, { level: 0, columns, nested, open, path: [] });
      for (const element of elements) element.setAttribute('aria-rowindex', String(number + 1));
      return elements;
    },

    /** Does what the button in a row is for. `add` is for Shift on a sort button. */
    click(button: Element, add: boolean): void {
      controls.get(button)?.click(add);
    },

    /**
     * Call before the rows are drawn anew. If a button in them has focus, returns what gives focus to the same button
     * afterwards, or to `otherwise` when that row is no longer drawn.
     */
    keepFocus(otherwise: HTMLElement): (() => void) | undefined {
      const focused = (options.table.getRootNode() as ShadowRoot).activeElement;
      const was = focused && controls.get(focused);
      if (!was) return undefined;
      return () => {
        if (focused.isConnected) return;
        const again = [...options.table.querySelectorAll('button')].find((button) => {
          const control = controls.get(button);
          return (
            control?.name === was.name &&
            control.path.length === was.path.length &&
            control.path.every((key, i) => key === was.path[i])
          );
        });
        (again ?? otherwise).focus({ preventScroll: true });
      };
    },
  };
}
