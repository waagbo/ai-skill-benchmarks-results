import { createPositions } from '../model/virtual.js';
import type { Row } from '../types.js';
import { el } from './dom.js';

/** Pages of more rows than this draw only the rows in and near view. */
const COMPLETE_UP_TO = 100;
/** Rows drawn above and below the view. */
const MARGIN = 10;

export interface RowSource {
  columnCount: number;
  create(row: Row): HTMLTableRowElement;
  /** Roughly the height of what is open under the row; 0 when closed. */
  openHeight(row: Row): number;
  /** The row that holds what is open under the row, if it is open. */
  detail(row: Row): HTMLTableRowElement | undefined;
}

/** Draws the rows of a page into a tbody, reusing the elements of rows that stay. */
export function createBody(viewport: HTMLElement, table: HTMLTableElement, tbody: HTMLTableSectionElement) {
  let rows: readonly Row[] = [];
  let source: RowSource | undefined;
  let mounted = new Map<Row, HTMLTableRowElement>();
  const rowOf = new WeakMap<Element, Row>();
  const measured = new WeakMap<Row, number>();
  let rowHeight = 40;
  let positions: ReturnType<typeof createPositions> | undefined;
  /** The rows last drawn, to skip a scroll that changes nothing. */
  let drawn = '';

  const getPositions = () => {
    if (!positions) {
      const open = new Map<number, number>();
      rows.forEach((row, index) => {
        const estimate = source?.openHeight(row) ?? 0;
        if (estimate > 0) open.set(index, measured.get(row) ?? estimate);
      });
      positions = createPositions(rows.length, rowHeight, open);
    }
    return positions;
  };

  const focused = () => (tbody.getRootNode() as ShadowRoot).activeElement as HTMLElement | null;

  /** The row that holds the keyboard focus, or what is open under it. */
  function focusedRow(): Row | undefined {
    let element: Element | null = focused();
    while (element && element !== tbody) {
      if (element.parentElement === tbody) return rowOf.get(element);
      element = element.parentElement;
    }
    return undefined;
  }

  function wanted(): number[] {
    if (rows.length <= COMPLETE_UP_TO) return [...rows.keys()];
    const height = Math.max(viewport.clientHeight, 600);
    const first = Math.max(getPositions().indexAt(viewport.scrollTop) - MARGIN, 0);
    const last = Math.min(getPositions().indexAt(viewport.scrollTop + height) + MARGIN, rows.length - 1);
    const indices = Array.from({ length: last - first + 1 }, (_, i) => first + i);
    // The focused row stays, however far away it is.
    const row = focusedRow();
    const kept = row === undefined ? -1 : rows.indexOf(row);
    if (kept >= 0 && kept < first) indices.unshift(kept);
    if (kept > last) indices.push(kept);
    return indices;
  }

  function spacer(height: number): HTMLTableRowElement {
    const cell = el('td', { colspan: source?.columnCount ?? 1 });
    cell.style.height = `${height}px`;
    return el('tr', { class: 'spacer', 'aria-hidden': 'true' }, cell);
  }

  const keyOf = (indices: number[]) => `${indices.join()}:${rowHeight}`;

  function draw(force: boolean): void {
    if (!source) return;
    const indices = wanted();
    if (!force && keyOf(indices) === drawn) return;
    put(indices);
    // Drawn again with the true heights, but not until nothing differs: rows of different heights
    // would never settle.
    for (let again = 0; again < 2 && rows.length > COMPLETE_UP_TO && measure(); again++) put(wanted());
  }

  /** Makes the tbody hold the rows at `indices`, with room for the others. */
  function put(indices: number[]): void {
    if (!source) return;
    drawn = keyOf(indices);

    const at = rows.length > COMPLETE_UP_TO ? getPositions() : undefined;
    const focus = focused();
    const next = new Map<Row, HTMLTableRowElement>();
    const children: HTMLTableRowElement[] = [];
    let below = 0;
    for (const index of indices) {
      const row = rows[index] as Row;
      const tr = mounted.get(row) ?? source.create(row);
      next.set(row, tr);
      rowOf.set(tr, row);
      if (at && at.offset(index) > below) children.push(spacer(at.offset(index) - below));
      const detail = source.detail(row);
      // Rows left out are still counted for a screen reader; the heading is row 1.
      const number = at ? index + at.openBefore(index) + 2 : undefined;
      for (const [offset, element] of [tr, detail].entries()) {
        if (!element) continue;
        if (number) element.setAttribute('aria-rowindex', String(number + offset));
        else element.removeAttribute('aria-rowindex');
        children.push(element);
      }
      if (detail) rowOf.set(detail, row);
      if (at) below = at.offset(index + 1);
    }
    if (at && at.total > below) children.push(spacer(at.total - below));
    mounted = next;
    replace(children);
    if (at) table.setAttribute('aria-rowcount', String(rows.length + at.openBefore(rows.length) + 1));
    else table.removeAttribute('aria-rowcount');
    if (focus && focus.isConnected && focused() !== focus) focus.focus({ preventScroll: true });
  }

  /** Puts the elements into the tbody, moving as few as it can. */
  function replace(children: HTMLTableRowElement[]): void {
    const keep = new Set<Element>(children);
    for (const child of [...tbody.children]) if (!keep.has(child)) child.remove();
    children.forEach((child, index) => {
      const present = tbody.children[index];
      if (present !== child) tbody.insertBefore(child, present ?? null);
    });
  }

  /** Takes the true heights from what is drawn, and says whether they differ from those assumed. */
  function measure(): boolean {
    let changed = false;
    // An application's styles can make rows differ. The lowest is assumed for the rows not drawn, so
    // that those drawn always fill the view.
    let lowest = Infinity;
    for (const tr of mounted.values()) {
      const height = tr.getBoundingClientRect().height;
      if (height > 0) lowest = Math.min(lowest, height);
    }
    if (Number.isFinite(lowest) && Math.abs(lowest - rowHeight) > 0.5) {
      rowHeight = lowest;
      changed = true;
    }
    for (const row of mounted.keys()) {
      const detail = source?.detail(row);
      const open = detail?.getBoundingClientRect().height ?? 0;
      if (open > 0 && Math.abs(open - (measured.get(row) ?? source?.openHeight(row) ?? 0)) > 0.5) {
        measured.set(row, open);
        changed = true;
      }
    }
    if (changed) positions = undefined;
    return changed;
  }

  viewport.addEventListener('scroll', () => {
    if (rows.length > COMPLETE_UP_TO) draw(false);
  });
  new ResizeObserver(() => {
    if (rows.length > COMPLETE_UP_TO) draw(false);
  }).observe(viewport);

  return {
    /** Draws again after something under a row was opened, closed or sorted. */
    refresh(): void {
      positions = undefined;
      draw(true);
    },
    show(nextRows: readonly Row[], nextSource: RowSource): void {
      if (nextSource !== source) mounted = new Map();
      rows = nextRows;
      source = nextSource;
      positions = undefined;
      draw(true);
    },
  };
}
