/**
 * The rows of the main table. Long pages are windowed: only the rows near the visible
 * area are in the DOM, and spacer rows take the room of the others.
 */
import { element, icon } from './dom.js';
import {
  childrenOf,
  columnCount,
  dataRow,
  detailRow,
  pathOf,
  rowContexts,
  type TableConfig,
  type TreeState,
} from './render.js';

/** Up to this many rows are all rendered. */
const WINDOW_FROM = 150;
/** Rows rendered beyond the visible area on each side. */
const OVERSCAN = 10;

interface Entry {
  row: object;
  path: string;
  tr: HTMLTableRowElement;
  detail: HTMLTableRowElement | null;
}

export class Body {
  readonly #table: HTMLTableElement;
  readonly #tbody: HTMLTableSectionElement;
  readonly #scroller: HTMLElement;
  readonly state: TreeState = { open: new Set(), sort: new Map() };

  #rows: readonly object[] = [];
  #config: TableConfig = { columns: [], nested: null, rowKey: 'id' };
  #entries = new Map<string, Entry>();
  #rowHeight = 40;
  #detailHeights = new Map<string, number>();
  /** Positions of the open rows in `#rows`, ascending. */
  #openRows: { index: number; path: string }[] = [];
  readonly #spacers: HTMLTableRowElement[] = [];

  constructor(table: HTMLTableElement, tbody: HTMLTableSectionElement, scroller: HTMLElement) {
    this.#table = table;
    this.#tbody = tbody;
    this.#scroller = scroller;
  }

  get windowed(): boolean {
    return this.#rows.length > WINDOW_FROM;
  }

  /** Drops every rendered row, for when the columns change. */
  reset(config: TableConfig): void {
    this.#config = config;
    this.#entries.clear();
    this.#tbody.replaceChildren();
    this.#rows = [];
    this.#openRows = [];
    this.#detailHeights.clear();
  }

  show(rows: readonly object[]): void {
    const changed = rows.length !== this.#rows.length || rows.some((row, index) => row !== this.#rows[index]);
    if (changed) {
      this.#rows = rows;
      this.#findOpenRows();
    }
    this.render();
  }

  /** Brings the DOM up to date with the rows and the scroll position. */
  render(): void {
    this.#renderWindow();
    // Once more when the rows turn out to be taller or shorter than assumed. Only once: rows that
    // differ among themselves must not keep this going.
    if (this.windowed && this.#measure()) this.#renderWindow();
  }

  #renderWindow(): void {
    const rows = this.#rows;
    const [first, last] = this.#window();
    const wanted = new Set<number>();
    for (let index = first; index < last; index++) wanted.add(index);

    // A row with keyboard focus stays, wherever the user has scrolled to.
    const focused = this.#focusedEntry();
    if (this.windowed && focused) {
      const index = rows.indexOf(focused.row);
      if (index >= 0) wanted.add(index);
    }

    const entries = new Map<string, Entry>();
    const nodes: HTMLTableRowElement[] = [];
    let spacers = 0;
    let next = 0;
    const gap = (to: number) => {
      const height = this.#offset(to) - this.#offset(next);
      if (height > 0) nodes.push(this.#spacer(spacers++, height));
    };
    for (const index of [...wanted].sort((a, b) => a - b)) {
      const row = rows[index]!;
      const path = pathOf('', row, this.#config.rowKey);
      let entry = this.#entries.get(path);
      if (!entry || entry.row !== row) {
        entry = { row, path, tr: dataRow(row, this.#config, 0, path, this.state), detail: null };
      }
      this.#syncDetail(entry);
      for (const tr of [entry.tr, entry.detail]) {
        if (this.windowed) tr?.setAttribute('aria-rowindex', String(index + 2));
        else tr?.removeAttribute('aria-rowindex');
      }
      // Rows with the same key are still rendered one by one.
      entries.set(entries.has(path) ? `${path}\u001f${index}` : path, entry);
      gap(index);
      nodes.push(entry.tr);
      if (entry.detail) nodes.push(entry.detail);
      next = index + 1;
    }
    gap(rows.length);
    this.#entries = entries;
    this.#place(nodes);

    // Screen readers cannot count the rows of a windowed table themselves.
    const header = this.#table.tHead?.rows[0];
    if (this.windowed) {
      this.#table.setAttribute('aria-rowcount', String(rows.length + 1));
      header?.setAttribute('aria-rowindex', '1');
    } else {
      this.#table.removeAttribute('aria-rowcount');
      header?.removeAttribute('aria-rowindex');
    }
  }

  /** Opens or closes a row at any level. */
  toggle(tr: HTMLTableRowElement): void {
    const context = rowContexts.get(tr);
    if (!context || childrenOf(context.row, context.config).length === 0) return;
    const open = !this.state.open.has(context.path);
    if (open) this.state.open.add(context.path);
    else this.state.open.delete(context.path);

    const button = tr.querySelector<HTMLButtonElement>('[data-testid="open-button"]')!;
    button.setAttribute('aria-expanded', String(open));
    button.replaceChildren(icon(open ? 'open' : 'closed'));

    if (context.level === 0) {
      this.#findOpenRows();
      const entry = this.#entries.get(context.path);
      if (entry) this.#syncDetail(entry);
      if (entry?.detail) entry.tr.after(entry.detail);
    } else if (open) {
      tr.after(detailRow(context, this.state));
    } else {
      tr.nextElementSibling?.remove();
    }
    if (this.windowed) {
      this.#measure();
      this.render();
    }
  }

  #syncDetail(entry: Entry): void {
    const open = this.state.open.has(entry.path) && childrenOf(entry.row, this.#config).length > 0;
    if (open && !entry.detail) entry.detail = detailRow(rowContexts.get(entry.tr)!, this.state);
    else if (!open && entry.detail) {
      entry.detail.remove();
      entry.detail = null;
    }
  }

  /** Moves rows only when they are not where they belong, so that focus is not lost. */
  #place(nodes: HTMLTableRowElement[]): void {
    const keep = new Set<Node>(nodes);
    for (const child of [...this.#tbody.children]) {
      if (!keep.has(child)) child.remove();
    }
    let current = this.#tbody.firstChild;
    for (const node of nodes) {
      if (node === current) current = current.nextSibling;
      else this.#tbody.insertBefore(node, current);
    }
  }

  #spacer(position: number, height: number): HTMLTableRowElement {
    let spacer = this.#spacers[position];
    if (!spacer) {
      spacer = element('tr', { class: 'spacer', 'aria-hidden': 'true' }, element('td'));
      this.#spacers[position] = spacer;
    }
    const cell = spacer.cells[0]!;
    cell.colSpan = columnCount(this.#config);
    cell.style.height = `${height}px`;
    return spacer;
  }

  #window(): [number, number] {
    const count = this.#rows.length;
    if (!this.windowed) return [0, count];
    // The scroller usually does the scrolling; a table without a height limit scrolls with the page.
    const above = Math.max(0, -this.#scroller.getBoundingClientRect().top);
    const top = this.#scroller.scrollTop + above;
    // Nothing taller than the window can be seen. Rendering for all of it is cheap and needs no layout.
    const viewport = window.innerHeight;
    const first = Math.max(0, this.#indexAt(top) - OVERSCAN);
    const last = Math.min(count, this.#indexAt(top + viewport) + 1 + OVERSCAN);
    return [first, last];
  }

  /** The distance from the top of the body to a row. */
  #offset(index: number): number {
    let offset = index * this.#rowHeight;
    for (const open of this.#openRows) {
      if (open.index >= index) break;
      offset += this.#detailHeight(open);
    }
    return offset;
  }

  #detailHeight(open: { index: number; path: string }): number {
    const measured = this.#detailHeights.get(open.path);
    if (measured !== undefined) return measured;
    const children = childrenOf(this.#rows[open.index]!, this.#config).length;
    return (children + 1) * 35 + 25;
  }

  #indexAt(position: number): number {
    let low = 0;
    let high = this.#rows.length - 1;
    while (low < high) {
      const middle = (low + high + 1) >> 1;
      if (this.#offset(middle) <= position) low = middle;
      else high = middle - 1;
    }
    return Math.max(0, low);
  }

  /** Reads the real heights. `true` when the row height turned out different. */
  #measure(): boolean {
    let sum = 0;
    let count = 0;
    for (const entry of this.#entries.values()) {
      sum += entry.tr.getBoundingClientRect().height;
      count++;
      if (entry.detail?.isConnected) {
        const height = entry.detail.getBoundingClientRect().height;
        if (height > 0) this.#detailHeights.set(entry.path, height);
      }
    }
    const height = count > 0 ? sum / count : 0;
    if (height <= 0 || Math.abs(height - this.#rowHeight) < 0.5) return false;
    this.#rowHeight = height;
    return true;
  }

  #findOpenRows(): void {
    this.#openRows = [];
    if (this.state.open.size === 0 || !this.#config.nested) return;
    this.#rows.forEach((row, index) => {
      const path = pathOf('', row, this.#config.rowKey);
      if (this.state.open.has(path) && childrenOf(row, this.#config).length > 0) this.#openRows.push({ index, path });
    });
  }

  #focusedEntry(): Entry | null {
    const active = (this.#tbody.getRootNode() as ShadowRoot | Document).activeElement;
    if (!active || !this.#tbody.contains(active)) return null;
    for (const entry of this.#entries.values()) {
      if (entry.tr.contains(active) || entry.detail?.contains(active)) return entry;
    }
    return null;
  }
}
