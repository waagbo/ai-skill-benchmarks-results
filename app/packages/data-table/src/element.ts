/** The `<data-table>` element: it holds the query, gets the rows and keeps the view in step. */
import { applyQuery, lastPage } from './engine.ts';
import { emptyQuery, nextSort, parsePageSize, withFilter } from './query.ts';
import { styles } from './styles.ts';
import type { Choice, Column, NestedTable, PageSize, Query, Row, Source } from './types.ts';
import { choiceOf, choicesOf } from './values.ts';
import { Body } from './view/body.ts';
import { focusedIn, h } from './view/dom.ts';
import { createFilterPanel } from './view/filter-panel.ts';
import { createHeader, type Header } from './view/header.ts';
import { createPager, type Pager } from './view/pager.ts';
import type { RowContext } from './view/rows.ts';
import { createToolbar, type Toolbar } from './view/toolbar.ts';

/** How long a server is not asked while the user is typing. */
const TYPING_DELAY = 200;

type Status = 'ready' | 'loading' | 'error';
type State = 'loading' | 'empty' | 'error';

interface OpenPanel {
  field: string;
  element: HTMLDivElement;
  button: HTMLButtonElement;
}

/** Properties that a page may set before the element is defined, in the order to set them. */
const PROPERTIES = [
  'columns', 'nested', 'rowId', 'label', 'pageSize', 'loading', 'error', 'rows', 'source',
] as const;

// A server that renders React or reads this module has no `HTMLElement`.
const Base: typeof HTMLElement = globalThis.HTMLElement ?? (class {} as unknown as typeof HTMLElement);

export class DataTableElement extends Base {
  static readonly observedAttributes = ['page-size', 'label', 'loading', 'error'];

  #columns: readonly Column[] = [];
  #rows: readonly Row[] = [];
  #source: Source | undefined;
  #nested: NestedTable | undefined;
  #rowId = 'id';
  #label = 'Table';
  #loading = false;
  #error = false;
  #query: Query = emptyQuery();

  #status: Status = 'ready';
  /** The rows of the current page. */
  #page: readonly Row[] = [];
  /** The number of matching rows, and the search and filters that it was counted for. */
  #total: { key: string; value: number } | null = null;
  #request: AbortController | undefined;
  #timer: ReturnType<typeof setTimeout> | undefined;

  /** The values of status columns without choices that a server has sent. */
  readonly #seen = new Map<string, Set<string>>();

  #scheduled = false;
  #columnsChanged = true;
  #dataChanged = true;

  readonly #context: RowContext = {
    openRows: new Set(),
    nestedSorts: new Map(),
    onResize: () => this.#body.measure(),
  };

  readonly #frame: HTMLDivElement;
  readonly #scroller: HTMLDivElement;
  readonly #table: HTMLTableElement;
  readonly #caption: HTMLTableCaptionElement;
  readonly #head: HTMLTableSectionElement;
  readonly #live: HTMLDivElement;
  readonly #toolbar: Toolbar;
  readonly #pager: Pager;
  readonly #body: Body;
  #header: Header | undefined;
  #state: { name: State; element: HTMLDivElement } | undefined;
  #panel: OpenPanel | undefined;
  #observer: ResizeObserver | undefined;

  constructor() {
    super();
    const root = this.attachShadow({ mode: 'open' });
    const sheet = new CSSStyleSheet();
    sheet.replaceSync(styles);
    root.adoptedStyleSheets = [sheet];

    this.#toolbar = createToolbar({
      onSearch: (search) => this.#change({ search }, TYPING_DELAY),
      onRemove: (field) =>
        this.#change({ filters: withFilter(this.#query.filters, this.#columns, field, null) }),
      onClear: () => this.#change({ search: '', filters: [] }),
    });
    this.#pager = createPager({
      onPage: (page) => this.#change({ page }),
      onPageSize: (pageSize) => this.#change({ pageSize }),
    });

    this.#caption = h('caption', { class: 'sr-only' }, this.#label);
    this.#head = h('thead');
    this.#table = h('table', { class: 'main' }, this.#caption, this.#head, h('tbody'));
    // Focusable, so that the table can be scrolled with the keyboard.
    this.#scroller = h(
      'div',
      { class: 'scroll', tabindex: '0', role: 'region', 'aria-label': this.#label },
      this.#table,
    );
    this.#live = h('div', { class: 'sr-only', role: 'status' });
    this.#frame = h(
      'div',
      { class: 'frame' },
      this.#toolbar.element,
      this.#scroller,
      this.#pager.element,
      this.#live,
    );
    root.append(this.#frame);

    this.#body = new Body(this.#table, this.#scroller, this.#context);
    this.#scroller.addEventListener('scroll', () => {
      this.#body.draw();
      this.#placePanel();
    });
  }

  /** The columns of the table. */
  get columns(): readonly Column[] {
    return this.#columns;
  }

  set columns(columns: readonly Column[]) {
    if (columns === this.#columns) return;
    this.#columns = columns ?? [];
    // A filter or a sort order of a column that is gone, or that holds something else
    // now, would hide rows without a trace.
    const kinds = new Map(this.#columns.map((column) => [column.field, filterTypeOf(column)]));
    const { filters, sort } = this.#query;
    const kept = filters.filter((filter) => kinds.get(filter.field) === filter.type);
    const keptSort = sort && kinds.has(sort.field) ? sort : null;
    const queryChanged = kept.length !== filters.length || keptSort !== sort;
    this.#query = {
      ...this.#query,
      filters: kept,
      sort: keptSort,
      page: queryChanged ? 1 : this.#query.page,
    };
    this.#columnsChanged = true;
    // A server only has to be asked again when the query changed.
    this.#invalidate(!this.#source || queryChanged);
  }

  /** All rows, for a table that searches, filters, sorts and pages in the browser. */
  get rows(): readonly Row[] {
    return this.#rows;
  }

  set rows(rows: readonly Row[] | undefined) {
    const next = rows ?? [];
    if (next === this.#rows) return;
    this.#rows = next;
    if (this.#source) return;
    this.#total = null;
    this.#invalidate();
  }

  /** Gets one page at a time from a server. While it is set, `rows` is not used. */
  get source(): Source | undefined {
    return this.#source;
  }

  set source(source: Source | null | undefined) {
    const next = source ?? undefined;
    if (next === this.#source) return;
    this.#source = next;
    this.#total = null;
    this.#seen.clear();
    this.#invalidate();
  }

  /** The tables that a row can open. */
  get nested(): NestedTable | undefined {
    return this.#nested;
  }

  set nested(nested: NestedTable | null | undefined) {
    const next = nested ?? undefined;
    if (next === this.#nested) return;
    this.#nested = next;
    this.#columnsChanged = true;
    this.#invalidate(false);
  }

  /** The property that identifies a row. Default: `id`. */
  get rowId(): string {
    return this.#rowId;
  }

  set rowId(rowId: string | null | undefined) {
    const next = rowId || 'id';
    if (next === this.#rowId) return;
    this.#rowId = next;
    this.#invalidate(false);
  }

  /** The name of the table for screen readers. */
  get label(): string {
    return this.#label;
  }

  set label(label: string | null | undefined) {
    this.#label = label || 'Table';
    this.#caption.textContent = this.#label;
    this.#scroller.setAttribute('aria-label', this.#label);
  }

  /** How many rows a page has. Default: 25. */
  get pageSize(): PageSize {
    return this.#query.pageSize;
  }

  set pageSize(pageSize: PageSize | string | null | undefined) {
    const next = parsePageSize(pageSize);
    if (next === null || next === this.#query.pageSize) return;
    this.#query = { ...this.#query, pageSize: next, page: 1 };
    this.#invalidate();
  }

  /** Shows the loading state while the page gets the rows itself. */
  get loading(): boolean {
    return this.#loading;
  }

  set loading(loading: boolean | null | undefined) {
    if (Boolean(loading) === this.#loading) return;
    this.#loading = Boolean(loading);
    this.#invalidate();
  }

  /** Shows the error state when the page could not get the rows. "Try again" fires `retry`. */
  get error(): boolean {
    return this.#error;
  }

  set error(error: boolean | null | undefined) {
    if (Boolean(error) === this.#error) return;
    this.#error = Boolean(error);
    this.#invalidate();
  }

  /** The search, the filters, the sort order and the page that the table shows. */
  get query(): Query {
    return structuredClone(this.#query);
  }

  /** Gets the rows again: asks the server, or reads `rows` once more. */
  reload(): void {
    this.#total = null;
    this.#invalidate();
  }

  attributeChangedCallback(name: string, _before: string | null, value: string | null): void {
    if (name === 'page-size') this.pageSize = value;
    else if (name === 'label') this.label = value;
    else if (name === 'loading') this.loading = value !== null;
    else if (name === 'error') this.error = value !== null;
  }

  connectedCallback(): void {
    this.#takeEarlyProperties();
    this.#observer = new ResizeObserver(() => {
      this.#body.draw();
      this.#placePanel();
    });
    this.#observer.observe(this.#scroller);
    // A request that was stopped when the element left the document has to be made again.
    if (this.#status === 'loading') this.#dataChanged = true;
    this.#invalidate(false);
  }

  disconnectedCallback(): void {
    this.#cancel();
    this.#closePanel(false);
    this.#observer?.disconnect();
  }

  #takeEarlyProperties(): void {
    const element = this as unknown as Record<string, unknown>;
    for (const name of PROPERTIES) {
      if (!Object.hasOwn(element, name)) continue;
      const value = element[name];
      delete element[name];
      element[name] = value;
    }
  }

  /** Draws after the current task, so that setting several properties draws once. */
  #invalidate(dataChanged = true): void {
    this.#dataChanged ||= dataChanged;
    if (this.#scheduled) return;
    this.#scheduled = true;
    queueMicrotask(() => {
      this.#scheduled = false;
      if (!this.isConnected) return;
      if (this.#columnsChanged) this.#drawHeader();
      if (this.#dataChanged) this.#load();
      else this.#draw();
    });
  }

  /** An action of the user. */
  #change(patch: Partial<Query>, typingDelay = 0): void {
    const restarts = ['search', 'filters', 'sort', 'pageSize'].some((key) => key in patch);
    const next: Query = { ...this.#query, ...patch, ...(restarts ? { page: 1 } : {}) };
    // Typing does not always change a value, for example half of a date.
    const choices = (query: Query) =>
      JSON.stringify([query.search, query.filters, query.sort, query.pageSize]);
    if (choices(next) === choices(this.#query) && (restarts || next.page === this.#query.page)) return;
    this.#query = next;
    this.#scroller.scrollTop = 0;
    this.dispatchEvent(new CustomEvent('query-change', { detail: this.query }));
    this.#load(typingDelay);
  }

  #cancel(): void {
    clearTimeout(this.#timer);
    this.#request?.abort();
    this.#request = undefined;
  }

  /** Gets the rows of the current query. A newer call makes an older one of no effect. */
  #load(delay = 0): void {
    this.#dataChanged = false;
    this.#cancel();

    const source = this.#source;
    if (this.#loading || this.#error) {
      this.#status = this.#loading ? 'loading' : 'error';
      this.#page = [];
    } else if (source) {
      // Rows of an earlier query must not stay on the screen.
      this.#status = 'loading';
      this.#page = [];
      const request = new AbortController();
      this.#request = request;
      const start = () => void this.#ask(source, request.signal);
      if (delay > 0) this.#timer = setTimeout(start, delay);
      else start();
    } else {
      const { rows, total } = applyQuery(this.#rows, this.#columns, this.#query);
      this.#count(this.#query, total);
      this.#query.page = Math.min(this.#query.page, lastPage(total, this.#query.pageSize));
      this.#status = 'ready';
      this.#page = rows;
    }
    this.#draw();
  }

  async #ask(source: Source, signal: AbortSignal): Promise<void> {
    const query = this.query;
    try {
      const page = await source(query, { signal });
      if (signal.aborted) return;
      if (!Array.isArray(page?.rows) || !Number.isFinite(page.total)) {
        throw new TypeError('The source has to return { rows, total }.');
      }
      this.#count(query, page.total);
      // The rows on the server may have become fewer since the user chose the page.
      const last = lastPage(page.total, query.pageSize);
      if (query.page > last) {
        this.#query.page = last;
        this.#load();
        return;
      }
      this.#page = page.rows;
      this.#remember(page.rows);
      this.#status = 'ready';
      // The answer is here, so there is nothing left to abort.
      this.#request = undefined;
    } catch (error) {
      if (signal.aborted) return;
      this.#request = undefined;
      console.warn('data-table: the rows could not be loaded.', error);
      this.#status = 'error';
    }
    this.#draw();
  }

  #count(query: Query, total: number): void {
    this.#total = { key: matchKey(query), value: total };
  }

  #remember(rows: readonly Row[]): void {
    for (const column of this.#columns) {
      if (column.type !== 'status' || column.choices) continue;
      const seen = this.#seen.get(column.field) ?? new Set<string>();
      for (const choice of choicesOf(column, rows)) seen.add(choice.value);
      this.#seen.set(column.field, seen);
    }
  }

  /**
   * The list of a status filter. Without declared choices it has the values of the rows,
   * or with a server the values seen so far, and always the chosen ones.
   */
  #choicesFor(column: Column): Choice[] {
    if (column.choices) return column.choices.map(choiceOf);
    const filter = this.#query.filters.find((candidate) => candidate.field === column.field);
    const chosen = filter?.type === 'choices' ? filter.values : [];
    // The page on screen counts too: it can be older than the columns.
    const known = choicesOf(column, this.#source ? this.#page : this.#rows).map((choice) => choice.value);
    const seen = this.#source ? (this.#seen.get(column.field) ?? []) : [];
    return [...new Set([...seen, ...known, ...chosen])].map((value) => ({ value }));
  }

  #drawHeader(): void {
    this.#columnsChanged = false;
    this.#closePanel(false);
    this.#header = createHeader(this.#columns, {
      level: 0,
      expander: this.#nested !== undefined,
      onSort: (field) => this.#change({ sort: nextSort(this.#query.sort, field) }),
      onFilter: (field, button) => this.#toggleFilter(field, button),
    });
    this.#head.replaceChildren(this.#header.row);
  }

  #draw(): void {
    if (!this.isConnected || !this.#header) return;
    const { sort, filters, page, pageSize } = this.#query;
    this.#header.update(sort, new Set(filters.map((filter) => filter.field)));
    this.#toolbar.update(this.#query, this.#columns);

    // A table without columns is not set up yet, and has nothing to say.
    const state: State | null =
      this.#columns.length === 0 ? null
      : this.#status !== 'ready' ? this.#status
      : this.#page.length === 0 ? 'empty'
      : null;
    // While the next rows are on their way, the table keeps its height.
    if (state !== 'loading') this.#scroller.style.minHeight = '';
    else if (!this.#scroller.style.minHeight) {
      this.#scroller.style.minHeight = `${this.#scroller.offsetHeight}px`;
    }

    if (state === null) {
      this.#showState(null);
      this.#body.show(this.#page, { columns: this.#columns, rowId: this.#rowId, nested: this.#nested });
    } else {
      this.#body.clear();
      this.#showState(state);
    }
    this.#table.setAttribute('aria-busy', String(state === 'loading'));

    const counted = this.#columns.length > 0 && this.#total?.key === matchKey(this.#query);
    const total = counted ? this.#total!.value : null;
    this.#pager.update(page, pageSize, total);
    this.#announce(state);
  }

  #announce(state: State | null): void {
    const text =
      state === 'loading' ? 'Loading'
      : state === 'error' ? 'The rows could not be loaded'
      : state === 'empty' ? 'Nothing found'
      : `Rows ${this.#pager.element.firstElementChild!.textContent}`;
    if (this.#live.textContent !== text) this.#live.textContent = text;
  }

  #showState(name: State | null): void {
    if (this.#state && this.#state.name === name) return;
    if (this.#state) {
      const focused = focusedIn(this.#scroller);
      if (focused && this.#state.element.contains(focused)) this.#scroller.focus({ preventScroll: true });
      this.#state.element.remove();
      this.#state = undefined;
    }
    if (!name) return;

    const element = h('div', { class: 'state', 'data-testid': `table-${name}` });
    if (name === 'loading') {
      element.append(h('span', { class: 'spinner', 'aria-hidden': 'true' }), 'Loading');
    } else if (name === 'empty') {
      const narrowed = this.#query.search !== '' || this.#query.filters.length > 0;
      element.append(
        h('strong', {}, 'Nothing found'),
        h('span', {}, narrowed ? 'No rows match the search and the filters.' : 'There are no rows.'),
      );
    } else {
      const retry = h('button', { type: 'button', class: 'button', 'data-testid': 'table-retry' }, 'Try again');
      retry.addEventListener('click', () => {
        this.dispatchEvent(new CustomEvent('retry'));
        if (this.#source) this.#load();
      });
      element.append(
        h('strong', {}, 'The rows could not be loaded'),
        h('span', {}, 'Check the connection and try again.'),
        retry,
      );
    }
    this.#scroller.append(element);
    this.#state = { name, element };
  }

  #toggleFilter(field: string, button: HTMLButtonElement): void {
    if (this.#panel?.field === field) {
      this.#closePanel(true);
      return;
    }
    this.#closePanel(false);
    const column = this.#columns.find((candidate) => candidate.field === field)!;

    const element = createFilterPanel({
      column,
      filter: this.#query.filters.find((filter) => filter.field === field),
      choices: column.type === 'status' ? this.#choicesFor(column) : [],
      onChange: (filter, typing) =>
        this.#change(
          { filters: withFilter(this.#query.filters, this.#columns, field, filter) },
          typing ? TYPING_DELAY : 0,
        ),
    });

    // The panel is not next to its button in the document. Two stops around its
    // fields lead Tab and Shift+Tab back to where they would go from the button.
    const before = h('span', { tabindex: '0', class: 'sr-only' });
    const after = h('span', { tabindex: '0', class: 'sr-only' });
    before.addEventListener('focus', () => this.#closePanel(true));
    after.addEventListener('focus', () => {
      const stops = [...this.#frame.querySelectorAll<HTMLElement>('button, input, select, [tabindex="0"]')]
        .filter((stop) => !element.contains(stop) && !stop.matches(':disabled') && stop.checkVisibility());
      this.#closePanel(false);
      (stops[stops.indexOf(button) + 1] ?? button).focus();
    });
    element.prepend(before);
    element.append(after);
    element.addEventListener('focusout', (event) => {
      const next = event.relatedTarget as Node | null;
      if (next && next !== button && !element.contains(next)) this.#closePanel(false);
    });

    this.#panel = { field, element, button };
    this.#frame.append(element);
    button.setAttribute('aria-expanded', 'true');
    this.#placePanel();
    document.addEventListener('pointerdown', this.#onPointerDown, true);
    document.addEventListener('keydown', this.#onKeyDown);
    (element.querySelector('input') ?? element).focus();
  }

  #closePanel(focusButton: boolean): void {
    const panel = this.#panel;
    if (!panel) return;
    this.#panel = undefined;
    document.removeEventListener('pointerdown', this.#onPointerDown, true);
    document.removeEventListener('keydown', this.#onKeyDown);
    panel.button.setAttribute('aria-expanded', 'false');
    if (focusButton) panel.button.focus();
    panel.element.remove();
  }

  #placePanel(): void {
    if (!this.#panel) return;
    const { element, button } = this.#panel;
    const frame = this.#frame.getBoundingClientRect();
    const anchor = button.getBoundingClientRect();
    const left = Math.min(anchor.left - frame.left - 16, frame.width - element.offsetWidth - 8);
    element.style.left = `${Math.max(8, left)}px`;
    element.style.top = `${anchor.bottom - frame.top + 4}px`;
  }

  readonly #onPointerDown = (event: Event) => {
    const path = event.composedPath();
    if (!path.includes(this.#panel!.element) && !path.includes(this.#panel!.button)) this.#closePanel(false);
  };

  readonly #onKeyDown = (event: KeyboardEvent) => {
    if (event.key !== 'Escape') return;
    event.preventDefault();
    this.#closePanel(true);
  };
}

/** The kind of filter that a column has. */
function filterTypeOf(column: Column): string {
  return column.type === 'status' ? 'choices' : (column.type ?? 'text');
}

/** What the number of matching rows depends on. */
function matchKey(query: Query): string {
  return JSON.stringify([query.search, query.filters]);
}
