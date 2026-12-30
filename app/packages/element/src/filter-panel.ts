// The filter button in a heading of the main table, and the panel it opens. The panel is in the document only while
// it is open, after its button, so that Tab leads from the one into the other.
import { filterKind, type Condition } from './filter-kinds.ts';
import type { Filter } from './query.ts';
import type { Column } from './types.ts';

const FUNNEL =
  '<svg aria-hidden="true" viewBox="0 0 12 12" width="12" height="12"><path d="M0.5 1h11L7.5 6v5.5l-3-2V6z"/></svg>';

/** The space between the panel and its button, and between the panel and the edges of the window. */
const GAP = 4;

/** The button that opens a column's filter, to put in its heading. Nothing when the column's type has no filter. */
export function filterButton(column: Column): HTMLButtonElement | undefined {
  if (!filterKind(column)) return undefined;
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'filter';
  button.dataset.testid = 'filter-button';
  button.setAttribute('aria-haspopup', 'dialog');
  button.setAttribute('aria-expanded', 'false');
  button.innerHTML = FUNNEL;
  return button;
}

/** Marks the buttons of the filtered columns. */
export function showFilters(
  headings: HTMLTableRowElement,
  columns: readonly Column[],
  filters: readonly Filter[],
): void {
  for (const heading of headings.cells) {
    const column = columns.find((column) => column.field === heading.dataset.field);
    const button = heading.querySelector('[data-testid=filter-button]');
    if (!column || !button) continue;
    const active = filters.some((filter) => filter.field === column.field);
    button.toggleAttribute('data-active', active);
    button.setAttribute('aria-label', `Filter ${column.header}${active ? ' (active)' : ''}`);
  }
}

/** What the panel needs from the table it is in. */
export interface FilterPanelOptions {
  root: ShadowRoot;
  /** The headings of the main table. */
  headings: HTMLTableRowElement;
  /** What scrolls the headings sideways. */
  scroll: HTMLElement;
  columns(): readonly Column[];
  filters(): readonly Filter[];
  /** The user has changed the condition of a column. `typed` says that more typing may follow. */
  change(field: string, condition: Condition | undefined, typed?: boolean): void;
}

export function createFilterPanel(options: FilterPanelOptions) {
  const { root, headings, scroll } = options;
  /** The open panel, its column as it was when the fields were made, and what stops the listening when it closes. */
  let open: { field: string; madeFor: string; panel: HTMLElement; listening: AbortController } | undefined;

  const column = (field: string) => options.columns().find((column) => column.field === field);

  function button(field: string): HTMLButtonElement | null | undefined {
    const heading = [...headings.cells].find((cell) => cell.dataset.field === field);
    return heading?.querySelector<HTMLButtonElement>('[data-testid=filter-button]');
  }

  function fill(panel: HTMLElement, of: Column): void {
    const title = document.createElement('div');
    title.className = 'filter-title';
    title.textContent = of.header;
    const condition = options.filters().find((filter) => filter.field === of.field);
    panel.setAttribute('aria-label', `Filter ${of.header}`);
    panel.replaceChildren(
      title,
      ...filterKind(of)!.fields(of, condition, (condition, typed) => options.change(of.field, condition, typed)),
    );
  }

  /** Below the button, or above it when there is only room there, and within the window. */
  function place(): void {
    const at = open && button(open.field)?.getBoundingClientRect();
    if (!open || !at) return;
    const { panel } = open;
    const { clientWidth, clientHeight } = document.documentElement;
    const { offsetWidth: width, offsetHeight: height } = panel;
    const above = at.bottom + GAP + height > clientHeight && at.top - GAP - height >= 0;
    panel.style.left = `${Math.max(GAP, Math.min(at.left - 16, clientWidth - width - GAP))}px`;
    panel.style.top = `${above ? at.top - GAP - height : at.bottom + GAP}px`;
  }

  /** Puts the panel after its button and shows it above everything else, so that nothing cuts it off. */
  function attach(panel: HTMLElement, opener: HTMLButtonElement): void {
    opener.after(panel);
    opener.setAttribute('aria-expanded', 'true');
    panel.showPopover();
  }

  function close(): void {
    if (!open) return;
    const { field, panel, listening } = open;
    open = undefined;
    listening.abort();
    panel.remove();
    button(field)?.setAttribute('aria-expanded', 'false');
  }

  /** Closes the panel and gives focus back to its button, leaving the page where it is. */
  function closeToButton(): void {
    const field = open?.field;
    close();
    if (field !== undefined) button(field)?.focus({ preventScroll: true });
  }

  /** Whether focus is on something of its own, as opposed to nowhere, the rows, or what the table lies in. */
  function focusIsTaken(): boolean {
    const inside = root.activeElement;
    if (inside) return inside !== scroll && !open?.panel.contains(inside);
    // A press on nothing leaves focus on the page, or on whatever the table lies in.
    const outside = document.activeElement;
    if (!outside || outside === document.body) return false;
    for (let node: Node | null = root.host; node; node = node.parentNode ?? (node as ShadowRoot).host ?? null) {
      if (node === outside) return false;
    }
    return true;
  }

  function listen(signal: AbortSignal): void {
    const inPanel = (path: EventTarget[]) => Boolean(open && path.includes(open.panel));
    const isOwn = (path: EventTarget[]) => inPanel(path) || Boolean(open && path.includes(button(open.field)!));
    // A press that begins in the panel and ends outside, as when selecting text, is not a click elsewhere.
    let pressed = false;
    let pressedInPanel = false;
    const capture = { capture: true, signal };

    document.addEventListener(
      'keydown',
      (event) => {
        if (event.key !== 'Escape' || event.isComposing) return;
        event.preventDefault();
        event.stopPropagation();
        closeToButton();
      },
      capture,
    );
    document.addEventListener(
      'pointerdown',
      (event) => {
        pressed = true;
        pressedInPanel = inPanel(event.composedPath());
      },
      capture,
    );
    for (const end of ['pointerup', 'pointercancel']) document.addEventListener(end, () => (pressed = false), capture);
    document.addEventListener(
      'click',
      (event) => {
        const fromPanel = pressedInPanel;
        pressedInPanel = false;
        if (fromPanel || isOwn(event.composedPath())) return;
        // By now the press has moved focus, if it was on something that takes it.
        if (focusIsTaken()) close();
        else closeToButton();
      },
      capture,
    );
    // Tab leads out of the panel. What a press does to focus is left to the click.
    root.addEventListener(
      'focusout',
      (event) => {
        const to = (event as FocusEvent).relatedTarget;
        if (pressed || !to || !isOwn(event.composedPath())) return;
        if (to !== button(open!.field) && !open!.panel.contains(to as Node)) close();
      },
      { signal },
    );
    addEventListener('scroll', place, capture);
    addEventListener('resize', place, { signal });
    scroll.addEventListener('scroll', place, { signal });
  }

  return {
    /** Opens the column's filter, or closes it when it is the open one. */
    toggle(field: string): void {
      const wasOpen = open?.field === field;
      if (wasOpen) return closeToButton();
      close();
      const of = column(field);
      const opener = button(field);
      if (!of || !opener) return;
      const panel = document.createElement('div');
      panel.className = 'filter-panel';
      panel.dataset.testid = 'filter-panel';
      panel.popover = 'manual';
      panel.setAttribute('role', 'dialog');
      // So that a press on its own text or padding keeps focus in it.
      panel.tabIndex = -1;
      fill(panel, of);
      const listening = new AbortController();
      open = { field, madeFor: JSON.stringify(of), panel, listening };
      attach(panel, opener);
      place();
      listen(listening.signal);
      panel.querySelector('input')?.focus({ preventScroll: true });
    },

    close,
    place,

    /** The heading the open panel is in, if its column is as it was. */
    unchangedHeading(): HTMLTableCellElement | undefined {
      const of = open && column(open.field);
      return of && JSON.stringify(of) === open!.madeFor ? (open!.panel.closest('th') ?? undefined) : undefined;
    },

    /** Call before the headings are drawn anew. Returns what puts an open panel back under its column's heading. */
    keepOpen(): () => void {
      if (!open) return () => {};
      const fields = [...open.panel.querySelectorAll('input')];
      const focused = fields.indexOf(root.activeElement as HTMLInputElement);
      return () => {
        if (!open) return;
        const of = column(open.field);
        const opener = button(open.field);
        if (!of || !opener) return close();
        const madeFor = JSON.stringify(of);
        if (madeFor !== open.madeFor) fill(open.panel, of);
        open.madeFor = madeFor;
        if (opener.nextElementSibling !== open.panel) attach(open.panel, opener);
        place();
        open.panel.querySelectorAll('input')[focused]?.focus({ preventScroll: true });
      };
    },
  };
}
