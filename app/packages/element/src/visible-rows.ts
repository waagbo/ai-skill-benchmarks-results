// Draws the rows of a page under the headings. A long page has only the rows near the visible area in the document,
// with empty space standing in for the others, so that it is quick to change to and to scroll (ADR 0003).
// Rows may differ widely in height.
import type { Row } from './types.ts';

/** A page of at most this many rows is drawn in full. */
const DRAWN_IN_FULL = 100;
/** How far above and below the visible area rows are drawn, in pixels. */
const MARGIN = 400;
/** The height a row is taken to have until one has been measured. */
const FIRST_GUESS = 40;

export function createVisibleRows(scroll: HTMLElement, table: HTMLTableElement) {
  let rows: readonly Row[] = [];
  let draw: (row: Row, index: number) => HTMLTableRowElement[];
  // Each row has a row group of its own, by its index. Whatever else belongs under a row goes in the same group.
  const drawn = new Map<number, HTMLTableSectionElement>();
  let spacers: HTMLTableSectionElement[] = [];
  /** The indexes drawn, as text, to tell when nothing needs doing. Unset when the spacers are out of date. */
  let placed: string | undefined;
  const heights = new WeakMap<Row, number>();
  /** The smallest height measured, which is taken for every row not measured yet. */
  let rowHeight: number | undefined;
  /** `offsets[i]` is the distance from the first row to row `i`, by the heights known. */
  let offsets = new Float64Array(1);

  function computeOffsets(): void {
    offsets = new Float64Array(rows.length + 1);
    for (let i = 0; i < rows.length; i++) offsets[i + 1] = offsets[i]! + (heights.get(rows[i]!) ?? rowHeight ?? FIRST_GUESS);
    placed = undefined;
  }

  /** The index of the row at a distance from the first one. */
  function indexAt(distance: number): number {
    let low = 0;
    let high = rows.length - 1;
    while (low < high) {
      const middle = Math.ceil((low + high) / 2);
      if (offsets[middle]! <= distance) low = middle;
      else high = middle - 1;
    }
    return low;
  }

  /** The indexes of the rows to draw when scrolled to `top` with `height` to fill, in order. */
  function wanted(top: number, height: number): number[] {
    if (rows.length <= DRAWN_IN_FULL) return [...rows.keys()];
    const indexes = new Set<number>();
    const last = indexAt(top + height + MARGIN);
    for (let i = indexAt(top - MARGIN); i <= last; i++) indexes.add(i);
    // The row holding focus stays drawn, and its neighbours, so that Tab leads on from it.
    const focus = (table.getRootNode() as ShadowRoot).activeElement;
    for (const [index, group] of drawn) {
      if (!group.contains(focus)) continue;
      for (let i = Math.max(0, index - 1); i <= Math.min(rows.length - 1, index + 1); i++) indexes.add(i);
    }
    return [...indexes].sort((a, b) => a - b);
  }

  function spacer(height: number): HTMLTableSectionElement {
    const group = document.createElement('tbody');
    group.className = 'spacer';
    group.setAttribute('aria-hidden', 'true');
    const cell = group.insertRow().insertCell();
    cell.colSpan = table.tHead?.rows[0]?.cells.length || 1;
    cell.style.height = `${height}px`;
    spacers.push(group);
    return group;
  }

  /** Puts the rows with these indexes in the table, and spacers where rows are left out. */
  function place(indexes: readonly number[]): void {
    if (String(indexes) === placed) return;
    placed = String(indexes);
    for (const old of spacers) old.remove();
    spacers = [];
    const keep = new Set(indexes);
    for (const [index, group] of drawn) {
      if (keep.has(index)) continue;
      group.remove();
      drawn.delete(index);
    }
    // From the last to the first, so that a row already there, which may hold focus, is never moved.
    let next: Node | null = null;
    let end = rows.length;
    for (let i = indexes.length - 1; i >= 0; i--) {
      const index = indexes[i]!;
      let group = drawn.get(index);
      if (!group) {
        group = document.createElement('tbody');
        group.append(...draw(rows[index]!, index));
        drawn.set(index, group);
        table.insertBefore(group, next);
      }
      if (index + 1 < end) table.insertBefore(spacer(offsets[end]! - offsets[index + 1]!), next);
      next = group;
      end = index;
    }
    if (end > 0) table.insertBefore(spacer(offsets[end]!), next);
  }

  /** Takes in the heights of the drawn rows. True if that moves any row. */
  function measure(): boolean {
    let changed = false;
    for (const [index, group] of drawn) {
      const height = group.getBoundingClientRect().height;
      if (!height) continue;
      // The last row has no line under it, so it says little about the others.
      if (index < rows.length - 1 && height < (rowHeight ?? Infinity)) {
        rowHeight = height;
        changed = true;
      }
      if (Math.abs(height - (offsets[index + 1]! - offsets[index]!)) > 0.1) changed = true;
      heights.set(rows[index]!, height);
    }
    return changed;
  }

  /** Draws what has come into view. What is visible stays where it is, though the space above it may change. */
  function update(): void {
    if (rows.length <= DRAWN_IN_FULL) return;
    const view = scroll.getBoundingClientRect();
    const anchor = [...drawn.values()].find((group) => {
      const box = group.getBoundingClientRect();
      return box.bottom > view.top && box.top < view.bottom;
    });
    const anchorTop = anchor?.getBoundingClientRect().top ?? 0;
    const atEnd = scroll.scrollTop > 0 && scroll.scrollTop + scroll.clientHeight >= scroll.scrollHeight - 1;

    // Rows turning out lower than expected can leave a gap, which the next pass fills.
    for (let pass = 0; pass < 3; pass++) {
      place(wanted(scroll.scrollTop, scroll.clientHeight));
      // Back to where it was before the next pass, which would otherwise draw for the wrong place.
      if (atEnd) scroll.scrollTop = scroll.scrollHeight;
      else if (anchor?.isConnected) {
        const shift = anchor.getBoundingClientRect().top - anchorTop;
        if (Math.abs(shift) >= 1) scroll.scrollTop += shift;
      }
      if (!measure()) break;
      computeOffsets();
    }
  }

  scroll.addEventListener('scroll', update, { passive: true });
  // The visible area changes size, or a row changes height, as when something opens under it. The drawing waits for
  // the next frame, as it changes what is observed.
  let frame = 0;
  const observer = new ResizeObserver(() => {
    cancelAnimationFrame(frame);
    frame = requestAnimationFrame(update);
  });
  observer.observe(scroll);
  observer.observe(table);

  return {
    /** Draws a new page of rows, each made by `drawRow`. How far down the user has scrolled is kept. */
    show(newRows: readonly Row[], drawRow: (row: Row, index: number) => HTMLTableRowElement[]): void {
      // Read before the old rows go, and nothing is read until the new ones are in: an empty table would scroll to the top.
      const { scrollTop, clientHeight } = scroll;
      rows = newRows;
      draw = drawRow;
      for (const group of drawn.values()) group.remove();
      drawn.clear();
      computeOffsets();
      place(wanted(scrollTop, clientHeight));
      update();
    },
  };
}
