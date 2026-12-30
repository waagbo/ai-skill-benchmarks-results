/** Headings, rows and nested tables. */
import { h, icon, reconcile, setAttributes, setIcon } from './dom.ts';
import { sortRows } from './query.ts';
import type { Column, NestedTable, Sort, SortDirection } from './types.ts';
import { choicesOf, formatValue, isEmpty, valueOf } from './values.ts';

/** What the user has opened and sorted, so it survives when rows are rendered again. */
export interface ViewState {
  open: ReadonlySet<string>;
  nestedSorts: ReadonlyMap<string, Sort>;
  /** The key of each rendered row. */
  keys: WeakMap<Element, string>;
  nestedViews: WeakMap<Element, NestedView>;
}

const DEFAULT_ROW_ID = 'id';

export function rowIdOf(row: object, rowId: string | null | undefined): string {
  const id = valueOf(row, rowId ?? DEFAULT_ROW_ID);
  return isEmpty(id) ? '' : String(id);
}

const objectNumbers = new WeakMap<object, number>();
let lastObjectNumber = 0;

/** A key per row that stays the same when the rows are sorted or loaded again. */
export function keysOf(rows: ReadonlyArray<object>, rowId: string | null | undefined, parentKey: string): string[] {
  const seen = new Set<string>();
  return rows.map((row, index) => {
    let id = rowIdOf(row, rowId);
    if (id === '') {
      let number = objectNumbers.get(row);
      if (number === undefined) objectNumbers.set(row, (number = ++lastObjectNumber));
      id = `\u0001${number}`;
    }
    let key = `${parentKey}\u001f${id}`;
    if (seen.has(key)) key = `${key}\u001f${index}`;
    seen.add(key);
    return key;
  });
}

/** What a row is called where it has to be told apart from others: the text of its first column. */
export function rowName(row: object, columns: ReadonlyArray<Column>, rowId: string | null | undefined): string {
  const first = columns[0];
  return first ? formatValue(valueOf(row, first.field), first) : rowIdOf(row, rowId);
}

export function childRows(row: object, nested: NestedTable): ReadonlyArray<object> {
  const rows = valueOf(row, nested.field);
  return Array.isArray(rows) ? (rows as object[]) : [];
}

export function createHeading(column: Column, level: number, withFilter: boolean): HTMLTableCellElement {
  const sort = h(
    'button',
    { type: 'button', class: 'sort', 'data-testid': 'sort-button' },
    h('span', {}, column.header),
    icon('sort'),
  );
  const filter = withFilter
    ? h(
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
      )
    : null;

  return h(
    'th',
    {
      scope: 'col',
      class: column.type === 'number' ? 'number' : null,
      'data-testid': 'header',
      'data-field': column.field,
      'data-level': level,
      // Without this a screen reader reads the name of the filter button as part of the heading.
      'aria-label': column.header,
    },
    h('span', { class: 'heading' }, sort, filter),
  );
}

/** The heading above the buttons that open rows. */
export function createOpenHeading(): HTMLTableCellElement {
  return h('th', { scope: 'col', class: 'open-cell' }, h('span', { class: 'sr-only' }, 'Details'));
}

export function showSort(heading: Element, direction: SortDirection | null): void {
  setAttributes(heading, {
    'aria-sort': direction === 'asc' ? 'ascending' : direction === 'desc' ? 'descending' : null,
  });
  const button = heading.querySelector('.sort');
  if (button) setIcon(button, direction ?? 'sort');
}

function createCell(row: object, column: Column, isRowHeading: boolean): HTMLTableCellElement {
  const value = valueOf(row, column.field);
  const text = formatValue(value, column);
  const cell = h(isRowHeading ? 'th' : 'td', {
    scope: isRowHeading ? 'row' : null,
    class: column.type === 'number' ? 'number' : null,
    'data-testid': 'cell',
    'data-field': column.field,
    title: text.length > 24 ? text : null,
  });

  if (column.type === 'status' && !isEmpty(value)) {
    // The dot only repeats what the text says, so colour is never the only sign.
    const dot = h('span', { class: 'dot', 'aria-hidden': 'true' });
    const color = choicesOf(column).find((choice) => choice.value === String(value))?.color;
    if (color) dot.style.backgroundColor = color;
    cell.append(dot, text);
  } else {
    cell.textContent = text;
  }
  return cell;
}

export function createRow(
  row: object,
  columns: ReadonlyArray<Column>,
  level: number,
  id: string,
  nested: NestedTable | null | undefined,
): HTMLTableRowElement {
  const name = rowName(row, columns, null) || id;
  const element = h('tr', { class: 'row', 'data-testid': 'row', 'data-level': level, 'data-row-id': id });

  if (nested) {
    const cell = h('td', { class: 'open-cell' });
    if (childRows(row, nested).length > 0) {
      cell.append(
        h(
          'button',
          {
            type: 'button',
            class: 'open',
            'data-testid': 'open-button',
            'aria-expanded': 'false',
            'aria-label': `${nested.label ?? 'Details'} of ${name}`,
          },
          icon('closed'),
        ),
      );
    }
    element.append(cell);
  }

  columns.forEach((column, index) => element.append(createCell(row, column, index === 0)));
  return element;
}

export function showOpen(row: Element, detail: Element | null): void {
  const button = row.querySelector('.open');
  if (!button) return;
  setAttributes(button, { 'aria-expanded': String(detail !== null), 'aria-controls': detail?.id });
  setIcon(button, detail ? 'opened' : 'closed');
}

let lastDetailNumber = 0;

/** The row below an open row, holding its nested table. */
export function createDetail(
  state: ViewState,
  nested: NestedTable,
  row: object,
  key: string,
  parentName: string,
  level: number,
  columnCount: number,
): HTMLTableRowElement {
  const view = new NestedView(state, nested, childRows(row, nested), key, parentName, level);
  return h(
    'tr',
    { class: 'detail', id: `detail-${++lastDetailNumber}` },
    h('td', { colspan: columnCount }, view.element),
  );
}

export class NestedView {
  readonly element: HTMLDivElement;
  readonly key: string;
  readonly #state: ViewState;
  readonly #config: NestedTable;
  readonly #rows: ReadonlyArray<object>;
  readonly #level: number;
  readonly #keys: Map<object, string>;
  readonly #rendered = new Map<string, { row: HTMLTableRowElement; detail: HTMLTableRowElement | null }>();
  readonly #headings: HTMLTableCellElement[];
  readonly #body = h('tbody');

  constructor(
    state: ViewState,
    config: NestedTable,
    rows: ReadonlyArray<object>,
    key: string,
    parentName: string,
    level: number,
  ) {
    this.#state = state;
    this.#config = config;
    this.#rows = rows;
    this.#level = level;
    this.key = key;

    const keys = keysOf(rows, config.rowId, key);
    this.#keys = new Map(rows.map((row, index) => [row, keys[index] as string]));

    this.#headings = config.columns.map((column) => createHeading(column, level, false));
    const table = h(
      'table',
      { class: 'nested', 'aria-label': `${config.label ?? 'Details'} of ${parentName}` },
      h('thead', {}, h('tr', {}, config.nested ? createOpenHeading() : null, ...this.#headings)),
      this.#body,
    );
    state.nestedViews.set(table, this);
    this.element = h('div', { class: 'detail-box' }, table);
    this.update();
  }

  update(): void {
    const sort = this.#state.nestedSorts.get(this.key) ?? null;
    this.#headings.forEach((heading) => {
      showSort(heading, sort && sort.field === heading.getAttribute('data-field') ? sort.direction : null);
    });

    const { columns, nested, rowId } = this.#config;
    const wanted: HTMLTableRowElement[] = [];

    for (const row of sortRows(this.#rows, columns, sort)) {
      const key = this.#keys.get(row) as string;
      const id = rowIdOf(row, rowId);
      let rendered = this.#rendered.get(key);
      if (!rendered) {
        rendered = { row: createRow(row, columns, this.#level, id, nested), detail: null };
        this.#rendered.set(key, rendered);
        this.#state.keys.set(rendered.row, key);
      }

      const open = nested && this.#state.open.has(key) && childRows(row, nested).length > 0;
      if (!open) rendered.detail = null;
      // The detail row spans this table, which has one column more for the open buttons.
      else {
        const name = rowName(row, columns, rowId);
        rendered.detail ??= createDetail(this.#state, nested, row, key, name, this.#level + 1, columns.length + 1);
      }
      showOpen(rendered.row, rendered.detail);

      wanted.push(rendered.row);
      if (rendered.detail) wanted.push(rendered.detail);
    }

    reconcile(this.#body, wanted);
  }
}
