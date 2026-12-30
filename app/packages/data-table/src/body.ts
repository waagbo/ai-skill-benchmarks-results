// The body of the main table. A page of up to 100 rows is drawn as a whole. A longer one has
// only the rows near view in the document, with spacers for the others.
import { h } from './dom.ts';
import { entry, nodes, type Context, type Entry, type TableLevel } from './nested.ts';
import { keyOf } from './open-state.ts';
import { children } from './query.ts';
import { windowOf } from './virtual.ts';

export const DRAWN_AS_A_WHOLE = 100;
const OVERSCAN = 10;

export class Body {
  readonly #table: HTMLTableElement;
  readonly #tbody: HTMLTableSectionElement;
  readonly #scroller: HTMLElement;
  readonly #entries = new Map<object, Entry>();
  #rows: object[] = [];
  #level: TableLevel | undefined;
  #context: Context | undefined;
  /** How many rows of the result come before the page. */
  #offset = 0;
  #columns = 1;
  #rowHeight = 40;
  /** The height below each open row, as it was last seen. */
  #below = new Map<unknown, number>();
  #frame = 0;

  constructor(table: HTMLTableElement, tbody: HTMLTableSectionElement, scroller: HTMLElement) {
    this.#table = table;
    this.#tbody = tbody;
    this.#scroller = scroller;
    scroller.addEventListener('scroll', () => this.#later(), { passive: true });
    new ResizeObserver(() => this.#later()).observe(scroller);
    // Draw on around a row that gets the focus at once: the next Tab may come before the scroll.
    tbody.addEventListener('focusin', event => {
      if (!this.#virtual) return;
      for (const [row, found] of this.#entries) {
        if (nodes(found).some(node => node.contains(event.target as Node))) return this.#window(this.#rows.indexOf(row));
      }
    });
  }

  get #virtual(): boolean {
    return this.#rows.length > DRAWN_AS_A_WHOLE;
  }

  /** Draws the rows of a page anew. `total` is how many rows the whole result has. */
  draw(rows: object[], offset: number, total: number, level: TableLevel, locale: string | undefined): void {
    this.#rows = rows;
    this.#offset = offset;
    this.#level = level;
    this.#context = { locale, resized: () => this.#resized() };
    this.#columns = level.columns.length + (level.nested ? 1 : 0);
    this.#entries.clear();
    const focused = focusedControl(this.#tbody);
    const head = this.#table.tHead?.rows[0];
    if (this.#virtual) {
      this.#table.setAttribute('aria-rowcount', String(total + 1));
      head?.setAttribute('aria-rowindex', '1');
    } else {
      this.#table.removeAttribute('aria-rowcount');
      head?.removeAttribute('aria-rowindex');
    }
    this.#window(undefined, true);
    // The first rows drawn tell how high a row really is, with the fonts of the page.
    const first = this.#tbody.querySelector('tr[data-testid="row"]')?.getBoundingClientRect().height;
    if (this.#virtual && first && Math.abs(first - this.#rowHeight) > 0.1) {
      this.#rowHeight = first;
      this.#window();
    }
    // The control that had the focus is drawn anew: give the new one the focus.
    if (focused) (this.#tbody.querySelector<HTMLElement>(focused) ?? this.#scroller).focus({ preventScroll: true });
  }

  #later(): void {
    if (!this.#virtual || this.#frame) return;
    this.#frame = requestAnimationFrame(() => {
      this.#frame = 0;
      this.#window();
    });
  }

  #resized(): void {
    if (this.#virtual) this.#window();
  }

  #entry(row: object): Entry {
    let found = this.#entries.get(row);
    if (!found) this.#entries.set(row, (found = entry(row, this.#level!, this.#context!)));
    return found;
  }

  /** The index and the height below of each open row. */
  #open(): [number, number][] {
    const { states, nested } = this.#level!;
    const open: [number, number][] = [];
    if (!states.any) return open;
    this.#rows.forEach((row, index) => {
      const count = states.of(row)?.open ? children(row, nested).length : 0;
      if (!count) return;
      const key = keyOf(row);
      const detail = this.#entries.get(row)?.detail;
      const seen = detail?.isConnected ? detail.getBoundingClientRect().height : 0;
      if (seen) this.#below.set(key, seen);
      open.push([index, seen || (this.#below.get(key) ?? (count + 1) * this.#rowHeight + 24)]);
    });
    return open;
  }

  /**
   * `focused` is the index of a row that has the focus: its neighbours are drawn too. With
   * `anew`, what is in the body is replaced in one step, so that the scrolled position holds.
   */
  #window(focused?: number, anew = false): void {
    if (!this.#level) return;
    if (!this.#virtual) {
      if (anew) this.#tbody.replaceChildren(...this.#rows.flatMap(row => nodes(this.#entry(row))));
      return;
    }
    const head = this.#table.tHead?.getBoundingClientRect().height ?? 0;
    const open = this.#open();
    const view = {
      count: this.#rows.length,
      rowHeight: this.#rowHeight,
      open,
      scrollTop: this.#scroller.scrollTop,
      height: Math.max(0, this.#scroller.clientHeight - head) || 600,
      overscan: OVERSCAN,
    };
    let { start, end, before, after } = windowOf(view);
    if (focused !== undefined && (focused - OVERSCAN < start || focused + OVERSCAN >= end)) {
      const offset = (index: number) => open.reduce((sum, [i, below]) => (i < index ? sum + below : sum), index * this.#rowHeight);
      start = Math.max(0, Math.min(start, focused - OVERSCAN));
      end = Math.min(this.#rows.length, Math.max(end, focused + OVERSCAN + 1));
      before = offset(start);
      after = offset(this.#rows.length) - offset(end);
    }
    const drawn = this.#rows.slice(start, end);
    if (anew) {
      const fresh = drawn.flatMap((row, i) => {
        const found = this.#entry(row);
        found.row.setAttribute('aria-rowindex', String(this.#offset + start + i + 2));
        return nodes(found);
      });
      this.#tbody.replaceChildren(this.#spacer(before), ...fresh, this.#spacer(after));
      return;
    }
    const keep = new Set(drawn);
    const active = (this.#tbody.getRootNode() as ShadowRoot).activeElement;
    let lostFocus = false;
    // Rows that stay are not moved, so that they keep the focus.
    for (const [row, found] of this.#entries) {
      if (keep.has(row)) continue;
      for (const node of nodes(found)) {
        lostFocus ||= !!active && node.contains(active);
        node.remove();
      }
      this.#entries.delete(row);
    }
    this.#tbody.querySelectorAll(':scope > .spacer').forEach(spacer => spacer.remove());
    let cursor: ChildNode | null = this.#tbody.firstChild;
    drawn.forEach((row, i) => {
      const found = this.#entry(row);
      found.row.setAttribute('aria-rowindex', String(this.#offset + start + i + 2));
      for (const node of nodes(found)) {
        if (node === cursor) cursor = node.nextSibling;
        else this.#tbody.insertBefore(node, cursor);
      }
    });
    this.#tbody.prepend(this.#spacer(before));
    this.#tbody.append(this.#spacer(after));
    if (lostFocus) this.#scroller.focus({ preventScroll: true });
  }

  #spacer(height: number): HTMLTableRowElement {
    const cell = h('td', { colspan: this.#columns });
    cell.style.height = `${height}px`;
    return h('tr', { class: 'spacer', 'aria-hidden': 'true' }, cell);
  }
}

/** A selector for the control in the body that has the focus, by the row and column it is for. */
function focusedControl(body: HTMLTableSectionElement): string | undefined {
  const active = (body.getRootNode() as ShadowRoot).activeElement as HTMLElement | null;
  if (!active || !body.contains(active)) return undefined;
  const quote = (value: string) => `"${CSS.escape(value)}"`;
  // Rows of different tables may have the same number: say which level and which table.
  const table = active.closest('table')!;
  const name = table.getAttribute('aria-label');
  const within = name === null ? '' : `table[aria-label=${quote(name)}] `;
  if (active.dataset.testid === 'open-button') {
    const row = active.closest('tr')!;
    const id = row.dataset.rowId;
    return id === undefined ? '.lost' : `${within}tr[data-level="${row.dataset.level}"][data-row-id=${quote(id)}] [data-testid="open-button"]`;
  }
  const heading = active.closest('th');
  if (!heading) return '.lost';
  return `${within}th[data-field=${quote(heading.dataset.field!)}] [data-testid="sort-button"]`;
}
