/**
 * The rows of the main table.
 *
 * A short page has all its rows in the document. A long one (such as all 10,000 rows)
 * has only the rows around the visible area, and two empty rows that keep the height.
 */
import { formatValue } from '../format.ts';
import type { Column, Row } from '../types.ts';
import { fieldOf } from '../values.ts';
import { focusedIn, h } from './dom.ts';
import { createCell, createRow, isOpen, nodesOf, type RowContext, type RowGroup, type TableSpec } from './rows.ts';

/** Pages with more rows than this draw only what can be seen. */
const WINDOW_FROM = 100;
/** Rows drawn above and below the visible area, so that Tab finds the next button. */
const OVERSCAN = 20;

export class Body {
  readonly #table: HTMLTableElement;
  readonly #body: HTMLTableSectionElement;
  readonly #scroller: HTMLElement;
  readonly #context: RowContext;

  #spec: TableSpec = { columns: [], rowId: 'id' };
  #rows: readonly Row[] = [];
  #windowed = false;
  #groups = new Map<number, RowGroup>();
  /** The positions of all open rows of a long page, also of those that are not drawn. */
  #open = new Set<number>();
  /** The height of the nested table of each open row that has been drawn, by position. */
  #extra = new Map<number, number>();
  #rowHeight = 40;
  #rowMeasured = false;
  #above = createSpacer();
  #below = createSpacer();

  constructor(table: HTMLTableElement, scroller: HTMLElement, context: RowContext) {
    this.#table = table;
    this.#body = table.tBodies[0]!;
    this.#scroller = scroller;
    this.#context = context;
    // Tab can be faster than the scroll events: the rows next to the one with the
    // focus are drawn at once, so that the next Tab finds them.
    this.#body.addEventListener('focusin', (event) => this.draw(event.target as Node));
  }

  show(rows: readonly Row[], spec: TableSpec): void {
    this.clear();
    this.#spec = spec;
    this.#rows = rows;
    this.#windowed = rows.length > WINDOW_FROM;

    if (!this.#windowed) {
      this.#body.append(
        ...rows.flatMap((row) => nodesOf(createRow(row, spec, 0, '', this.#context))),
      );
      return;
    }

    if (spec.nested && this.#context.openRows.size > 0) {
      rows.forEach((row, index) => {
        if (isOpen(row, spec, this.#context)) this.#open.add(index);
      });
    }
    const columns = spec.columns.length + (spec.nested ? 1 : 0);
    for (const spacer of [this.#above, this.#below]) spacer.cells[0]!.colSpan = columns;
    this.#body.append(createSizer(rows, spec), this.#above, this.#below);
    this.draw();
  }

  clear(): void {
    this.#keepFocus(this.#body);
    this.#body.replaceChildren();
    this.#table.removeAttribute('aria-rowcount');
    this.#groups.clear();
    this.#open.clear();
    this.#extra.clear();
    this.#rowMeasured = false;
    this.#rows = [];
    this.#windowed = false;
  }

  /** Draws the rows around the visible area. Call it after scrolling and resizing. */
  draw(focused?: Node): void {
    if (!this.#windowed) return;
    const top = this.#scroller.scrollTop;
    const height = this.#scroller.clientHeight || 600;
    let first = this.#indexAt(top);
    let end = this.#indexAt(top + height) + 1;
    for (const [index, group] of this.#groups) {
      if (focused && nodesOf(group).some((node) => node.contains(focused))) {
        first = Math.min(first, index);
        end = Math.max(end, index + 1);
      }
    }
    first = Math.max(0, first - OVERSCAN);
    end = Math.min(this.#rows.length, end + OVERSCAN);

    for (const [index, group] of this.#groups) {
      if (index >= first && index < end) continue;
      for (const node of nodesOf(group)) {
        this.#keepFocus(node);
        node.remove();
      }
      this.#groups.delete(index);
    }

    // Rows that stay are never moved, because moving an element takes the focus away from it.
    let previous: Element = this.#above;
    for (let index = first; index < end; index++) {
      let group = this.#groups.get(index);
      if (!group) {
        group = createRow(this.#rows[index]!, this.#spec, 0, '', this.#context);
        this.#groups.set(index, group);
        previous.after(...nodesOf(group));
      }
      previous = group.detail ?? group.row;
    }

    // The empty rows get their height before anything reads the layout. Otherwise the
    // content is too short for a moment, and the browser moves the scroll position up.
    this.#space();
    this.measure();
  }

  /** Reads the heights of the drawn rows again. Call it after a row opens or closes. */
  measure(): void {
    if (!this.#windowed) return;
    // The row at the top of the view stays where it is, also when a row above it
    // turns out to be higher than was known.
    const anchor = this.#indexAt(this.#scroller.scrollTop);
    const before = this.#offsetOf(anchor);

    for (const [index, group] of this.#groups) {
      // Once for each page: a height that varies by a pixel would move the rows again and again.
      if (!this.#rowMeasured && group.row.offsetHeight > 0) {
        this.#rowHeight = group.row.offsetHeight;
        this.#rowMeasured = true;
      }
      if (group.detail) {
        this.#open.add(index);
        if (group.detail.offsetHeight > 0) this.#extra.set(index, group.detail.offsetHeight);
      } else {
        this.#open.delete(index);
        this.#extra.delete(index);
      }
    }
    this.#space();
    this.#number();

    const moved = this.#offsetOf(anchor) - before;
    if (moved !== 0) this.#scroller.scrollTop += moved;
  }

  /** Tells screen readers where each drawn row is among all rows, nested tables included. */
  #number(): void {
    for (const [index, group] of this.#groups) {
      let openBefore = 0;
      for (const open of this.#open) if (open < index) openBefore++;
      const position = index + openBefore + 2;
      group.row.setAttribute('aria-rowindex', String(position));
      group.detail?.setAttribute('aria-rowindex', String(position + 1));
    }
    this.#table.setAttribute('aria-rowcount', String(this.#rows.length + this.#open.size + 1));
  }

  /** Gives the empty rows the height of the rows that are not drawn. */
  #space(): void {
    const drawn = [...this.#groups.keys()];
    const first = drawn.length ? Math.min(...drawn) : 0;
    const end = drawn.length ? Math.max(...drawn) + 1 : 0;
    setHeight(this.#above, this.#offsetOf(first));
    setHeight(this.#below, this.#offsetOf(this.#rows.length) - this.#offsetOf(end));
  }

  /** The distance from the first row to the top of the row at `index`. */
  #offsetOf(index: number): number {
    let offset = index * this.#rowHeight;
    for (const [open, height] of this.#extra) if (open < index) offset += height;
    return offset;
  }

  #indexAt(offset: number): number {
    let low = 0;
    let high = Math.max(0, this.#rows.length - 1);
    while (low < high) {
      const middle = Math.ceil((low + high) / 2);
      if (this.#offsetOf(middle) <= offset) low = middle;
      else high = middle - 1;
    }
    return low;
  }

  /** Before `node` leaves the document: keeps the focus inside the table. */
  #keepFocus(node: Node): void {
    const focused = focusedIn(this.#scroller);
    if (focused && node.contains(focused)) this.#scroller.focus({ preventScroll: true });
  }
}

function createSpacer(): HTMLTableRowElement {
  return h('tr', { class: 'spacer', 'aria-hidden': 'true' }, h('td'));
}

function setHeight(spacer: HTMLTableRowElement, height: number): void {
  spacer.hidden = height <= 0;
  spacer.cells[0]!.style.height = `${height}px`;
}

/**
 * A row that cannot be seen, with the longest value of each column. It gives the
 * columns their widths, so that they stay the same while the drawn rows change.
 */
function createSizer(rows: readonly Row[], spec: TableSpec): HTMLTableRowElement {
  const longest = (column: Column): unknown => {
    let value: unknown;
    let length = -1;
    for (const row of rows) {
      const candidate = fieldOf(row, column.field);
      // Formatting every number and date takes too long to be worth it: a date has
      // a fixed width, and the number with the longest digits is close enough.
      const text =
        column.type === 'status' ? (formatValue(column, candidate) ?? '') : String(candidate ?? '');
      if (text.length > length) {
        length = text.length;
        value = candidate;
      }
    }
    return value;
  };

  const sizer = h('tr', { class: 'sizer', 'aria-hidden': 'true' });
  if (spec.nested) sizer.append(h('td', { class: 'expander' }));
  for (const column of spec.columns) {
    const cell = createCell(column, longest(column));
    cell.removeAttribute('data-testid');
    sizer.append(cell);
  }
  return sizer;
}
