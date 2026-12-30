/** The `<data-table>` element. */
import { h, icon, reconcile, setAttributes } from './dom.ts';
import { createFilterPanel, describeFilter, filterTypeOf } from './filters.ts';
import { filterRows, pageCount, slicePage, sortRows } from './query.ts';
import {
  childRows,
  createDetail,
  createHeading,
  createOpenHeading,
  createRow,
  keysOf,
  NestedView,
  rowIdOf,
  rowName,
  showOpen,
  showSort,
  type ViewState,
} from './rows.ts';
import { styleSheet } from './styles.ts';
import type { Choice, Column, DataSource, Filter, NestedTable, PageSize, Query, Sort } from './types.ts';
import { choicesOf, formatNumber, isEmpty, valueOf } from './values.ts';
import { indexAt, offsetOf, type Extra } from './virtual.ts';
import { neededWidths, spreadWidths, textMeasure } from './widths.ts';

const PAGE_SIZES: ReadonlyArray<PageSize> = [10, 25, 50, 100, 'all'];
/** With more rows than this, only the rows in view are rendered. */
const VIRTUAL_ABOVE = 100;
/** Rows rendered above and below the rows in view. */
const OVERSCAN = 10;
/** A server is not asked for every key that is pressed. */
const TYPING_DELAY = 200;
const ANNOUNCE_DELAY = 500;
const OPEN_COLUMN_WIDTH = 40;
/** Into how many pieces the preferred width is cut, so that it can wrap. */
const WIDTH_PIECES = 40;

type Phase = 'ready' | 'loading' | 'error';
type State = 'loading' | 'empty' | 'error';

interface RenderedRow {
  row: object;
  element: HTMLTableRowElement;
  detail: HTMLTableRowElement | null;
}

// Lets the module be imported where there is no DOM, as when React renders on a server.
const Base: typeof HTMLElement = globalThis.HTMLElement ?? (class {} as typeof HTMLElement);

const filterKey = (query: Query) => JSON.stringify([query.search, query.filters]);

export class DataTableElement extends Base {
  static readonly observedAttributes = ['label', 'page-size', 'row-id', 'loading', 'error'];

  // What the application has given
  #columns: ReadonlyArray<Column> = [];
  #columnsSignature = '[]';
  #nested: NestedTable | null = null;
  #nestedSignature = 'null';
  #rows: ReadonlyArray<object> = [];
  #source: DataSource | null = null;

  // What the user has chosen
  #search = '';
  readonly #filters = new Map<string, Filter>();
  #sort: Sort | null = null;
  #page = 1;
  #pageSize: PageSize = 25;
  readonly #open = new Set<string>();
  readonly #nestedSorts = new Map<string, Sort>();

  // What is shown
  #phase: Phase = 'ready';
  /** The rows of the current page. */
  #view: ReadonlyArray<object> = [];
  #viewKeys: string[] = [];
  #total: number | null = null;
  /** The search and filters that `#total` belongs to. */
  #totalFor = '';

  // Requests to the source
  #request = 0;
  #abort: AbortController | null = null;
  #typingTimer: ReturnType<typeof setTimeout> | undefined;

  // Rendering
  #scheduled = false;
  #headerStale = false;
  #dataStale = false;
  #sorted: { sort: string; rows: ReadonlyArray<object> } | null = null;
  #rendered = new Map<string, RenderedRow>();
  #range: [number, number] = [0, 0];
  #rowHeight = 40;
  readonly #detailHeights = new Map<string, number>();
  #neededWidths: number[] | null = null;
  #viewportWidth = 0;
  #announcement: string | null = null;
  #announceTimer: ReturnType<typeof setTimeout> | undefined;
  #panel: { field: string; element: HTMLElement; button: HTMLElement; listeners: AbortController } | null = null;
  readonly #viewState: ViewState = {
    open: this.#open,
    nestedSorts: this.#nestedSorts,
    keys: new WeakMap<Element, string>(),
    nestedViews: new WeakMap<Element, NestedView>(),
  };

  // Elements that live as long as the table
  readonly #shadow: ShadowRoot;
  readonly #searchInput = h('input', {
    type: 'search',
    class: 'search',
    'data-testid': 'search',
    placeholder: 'Search',
    'aria-label': 'Search',
    autocomplete: 'off',
    spellcheck: 'false',
  });
  readonly #chips = h('ul', { class: 'chips', 'aria-label': 'Active filters', hidden: true });
  readonly #clear = h('button', { type: 'button', class: 'link', 'data-testid': 'filter-clear', hidden: true }, 'Clear all');
  readonly #viewport = h('div', { class: 'viewport', tabindex: '0', role: 'region' });
  readonly #cols = h('colgroup');
  readonly #head = h('thead');
  readonly #body = h('tbody');
  readonly #table = h('table', { class: 'main' }, this.#cols, this.#head, this.#body);
  readonly #pageInfo = h('span', { class: 'page-info', 'data-testid': 'page-info' });
  readonly #sizeSelect = h(
    'select',
    { 'data-testid': 'page-size' },
    ...PAGE_SIZES.map((size) => h('option', { value: String(size) }, size === 'all' ? 'All' : String(size))),
  );
  readonly #first = this.#pageButton('page-first', 'First page', '«');
  readonly #previous = this.#pageButton('page-previous', 'Previous page', '‹');
  readonly #next = this.#pageButton('page-next', 'Next page', '›');
  readonly #last = this.#pageButton('page-last', 'Last page', '»');
  /**
   * Gives the table a width of its own where the surroundings size to their content, such
   * as a float or a centred flex item. It wraps, so it does not stop the table shrinking.
   */
  readonly #preferredWidth = h(
    'div',
    { class: 'preferred-width', 'aria-hidden': 'true' },
    ...Array.from({ length: WIDTH_PIECES }, () => h('i')),
  );
  readonly #panels = h('div');
  readonly #live = h('div', { class: 'sr-only', role: 'status' });
  #stateElement: HTMLElement | null = null;

  #resizeObserver: ResizeObserver | null = null;
  #detailObserver: ResizeObserver | null = null;

  constructor() {
    super();
    this.#shadow = this.attachShadow({ mode: 'open' });
    this.#shadow.adoptedStyleSheets = [styleSheet()];
    this.#sizeSelect.value = String(this.#pageSize);

    const footer = h(
      'div',
      { class: 'footer' },
      this.#pageInfo,
      h(
        'div',
        { class: 'pager' },
        h('label', {}, 'Rows per page', this.#sizeSelect),
        h(
          'div',
          { class: 'buttons', role: 'group', 'aria-label': 'Pages' },
          this.#first,
          this.#previous,
          this.#next,
          this.#last,
        ),
      ),
    );
    this.#viewport.append(this.#table);
    this.#shadow.append(
      h(
        'div',
        { class: 'root' },
        this.#preferredWidth,
        h('div', { class: 'toolbar' }, this.#searchInput, this.#chips, this.#clear),
        this.#viewport,
        footer,
      ),
      this.#panels,
      this.#live,
    );
    this.#applyLabel();

    this.#shadow.addEventListener('click', (event) => this.#onClick(event));
    this.#searchInput.addEventListener('input', () => {
      if (this.#searchInput.value === this.#search) return;
      this.#search = this.#searchInput.value;
      this.#changed({ typing: true });
    });
    this.#sizeSelect.addEventListener('change', () => {
      const { value } = this.#sizeSelect;
      this.#pageSize = value === 'all' ? 'all' : (Number(value) as PageSize);
      this.#changed();
    });
    this.#viewport.addEventListener(
      'scroll',
      () => {
        this.#renderRows();
        this.#positionPanel();
      },
      { passive: true },
    );
    // Moving the focus scrolls at once, but the scroll event comes later. Without this,
    // fast presses of the Tab key could reach the end of the rendered rows.
    this.#viewport.addEventListener('focusin', () => this.#renderRows());
  }

  connectedCallback(): void {
    for (const property of ['columns', 'nested', 'rows', 'source', 'pageSize', 'label', 'rowId', 'loading', 'error']) {
      this.#upgrade(property);
    }

    this.#resizeObserver = new ResizeObserver(() => this.#onResize());
    this.#resizeObserver.observe(this.#viewport);
    this.#detailObserver = new ResizeObserver(() => requestAnimationFrame(() => this.#onDetailResize()));
    void document.fonts?.ready.then(() => {
      this.#neededWidths = null;
      this.#applyWidths();
    });
  }

  disconnectedCallback(): void {
    this.#closePanel(false);
    this.#resizeObserver?.disconnect();
    this.#detailObserver?.disconnect();
  }

  attributeChangedCallback(name: string, previous: string | null, value: string | null): void {
    if (previous === value) return;
    if (name === 'label') this.#applyLabel();
    else if (name === 'page-size') this.pageSize = (value === 'all' ? 'all' : Number(value)) as PageSize;
    else if (name === 'row-id') this.#dataChanged();
    else if (!this.#source) this.#invalidate('data');
  }

  // The API

  get columns(): ReadonlyArray<Column> {
    return this.#columns;
  }

  set columns(value: ReadonlyArray<Column> | null | undefined) {
    const columns = [...(value ?? [])];
    const signature = JSON.stringify(columns);
    if (signature === this.#columnsSignature) return;
    this.#columns = columns;
    this.#columnsSignature = signature;

    // Keep the choices of the user that still make sense.
    for (const [field, filter] of this.#filters) {
      const kept = columns.some((column) => column.field === field && filterTypeOf(column) === filter.type);
      if (!kept) this.#filters.delete(field);
    }
    if (this.#sort && !columns.some((column) => column.field === this.#sort?.field)) this.#sort = null;
    this.#sorted = null;
    this.#invalidate('header');
    this.#invalidate('data');
  }

  get nested(): NestedTable | null {
    return this.#nested;
  }

  set nested(value: NestedTable | null | undefined) {
    const signature = JSON.stringify(value ?? null);
    if (signature === this.#nestedSignature) return;
    this.#nested = value ?? null;
    this.#nestedSignature = signature;
    this.#open.clear();
    this.#nestedSorts.clear();
    this.#detailHeights.clear();
    this.#invalidate('header');
    this.#invalidate('data');
  }

  get rows(): ReadonlyArray<object> {
    return this.#rows;
  }

  set rows(value: ReadonlyArray<object> | null | undefined) {
    this.#rows = value ?? [];
    if (!this.#source) this.#dataChanged();
  }

  get source(): DataSource | null {
    return this.#source;
  }

  set source(value: DataSource<never> | DataSource | null | undefined) {
    const source = (value ?? null) as DataSource | null;
    if (source === this.#source) return;
    this.#source = source;
    this.#page = 1;
    this.#view = [];
    this.#viewKeys = [];
    this.#total = null;
    this.#dataChanged();
  }

  get pageSize(): PageSize {
    return this.#pageSize;
  }

  set pageSize(value: PageSize) {
    if (!PAGE_SIZES.includes(value) || value === this.#pageSize) return;
    this.#pageSize = value;
    this.#page = 1;
    this.#sizeSelect.value = String(value);
    this.#invalidate('data');
  }

  /** The accessible name of the table. */
  get label(): string {
    return this.getAttribute('label') ?? 'Table';
  }

  set label(value: string | null | undefined) {
    setAttributes(this, { label: value });
  }

  /** The property that identifies a row. */
  get rowId(): string {
    return this.getAttribute('row-id') ?? 'id';
  }

  set rowId(value: string | null | undefined) {
    setAttributes(this, { 'row-id': value });
  }

  /** With `rows`: the application is still fetching them. */
  get loading(): boolean {
    return this.hasAttribute('loading');
  }

  set loading(value: boolean | null | undefined) {
    this.toggleAttribute('loading', Boolean(value));
  }

  /** With `rows`: the application could not fetch them. */
  get error(): boolean {
    return this.hasAttribute('error');
  }

  set error(value: boolean | null | undefined) {
    this.toggleAttribute('error', Boolean(value));
  }

  /** The current search, filters, sort order and page. */
  get query(): Query {
    const filters = this.#columns.flatMap((column) => this.#filters.get(column.field) ?? []);
    return {
      search: this.#search,
      filters: structuredClone(filters),
      sort: this.#sort && { ...this.#sort },
      page: this.#page,
      pageSize: this.#pageSize === 'all' ? null : this.#pageSize,
    };
  }

  /** Fetches the current page again, or reads `rows` again after they were changed in place. */
  reload(): void {
    this.#sorted = null;
    this.#neededWidths = null;
    this.#rendered.clear();
    this.#invalidate('data');
  }

  // Changes

  #upgrade(property: string): void {
    // A property set before the element was defined hides the accessor of the class.
    if (!Object.prototype.hasOwnProperty.call(this, property)) return;
    const self = this as unknown as Record<string, unknown>;
    const value = self[property];
    delete self[property];
    self[property] = value;
  }

  #dataChanged(): void {
    this.#sorted = null;
    this.#neededWidths = null;
    this.#rendered.clear();
    this.#invalidate('data');
  }

  /** Collects properties that are set one after another into one update. */
  #invalidate(part: 'header' | 'data'): void {
    if (part === 'header') this.#headerStale = true;
    else this.#dataStale = true;
    if (this.#scheduled) return;
    this.#scheduled = true;
    queueMicrotask(() => this.#flush());
  }

  #flush(): void {
    this.#scheduled = false;
    if (this.#headerStale) {
      this.#headerStale = false;
      this.#renderHeader();
    }
    if (this.#dataStale) {
      this.#dataStale = false;
      this.#load();
    } else {
      this.#render();
    }
  }

  /** The user has changed the search, a filter, the sort order or the page. */
  #changed({ keepPage = false, typing = false, announcement = '' } = {}): void {
    if (!keepPage) this.#page = 1;
    this.#viewport.scrollTop = 0;
    this.#announcement = announcement;
    this.#load(typing);
    this.dispatchEvent(new CustomEvent('querychange', { detail: this.query, bubbles: true, composed: true }));
  }

  #setFilter(field: string, filter: Filter | null, typing: boolean): void {
    const current = this.#filters.get(field);
    if (JSON.stringify(current ?? null) === JSON.stringify(filter)) return;
    if (filter) this.#filters.set(field, filter);
    else this.#filters.delete(field);
    this.#changed({ typing });
  }

  // Rows

  #load(typing = false): void {
    clearTimeout(this.#typingTimer);
    this.#abort?.abort();
    this.#abort = null;
    const request = ++this.#request;
    const source = this.#source;

    if (!source) {
      this.#computeRows();
      this.#render();
      return;
    }

    const query = this.query;
    this.#phase = 'loading';
    this.#render();
    const send = () => void this.#fetchRows(source, query, request);
    if (typing) this.#typingTimer = setTimeout(send, TYPING_DELAY);
    else send();
  }

  async #fetchRows(source: DataSource, query: Query, request: number): Promise<void> {
    const abort = (this.#abort = new AbortController());
    try {
      const result = await source(query, { signal: abort.signal });
      // An answer to an earlier question is of no interest.
      if (request !== this.#request) return;
      if (!Array.isArray(result?.rows) || !Number.isInteger(result.total)) {
        throw new TypeError('The source of a data-table has to return { rows, total }.');
      }
      const pages = pageCount(result.total, query.pageSize);
      if (result.rows.length === 0 && result.total > 0 && query.page > pages) {
        // There are fewer rows than before.
        this.#page = pages;
        this.#load();
        return;
      }
      this.#phase = 'ready';
      this.#setResult(result.rows, result.total, query);
    } catch (error) {
      if (request !== this.#request) return;
      console.error(error);
      this.#phase = 'error';
    }
    this.#render();
  }

  #computeRows(): void {
    this.#phase = this.error ? 'error' : this.loading ? 'loading' : 'ready';
    if (this.#phase !== 'ready') {
      this.#total = null;
      return;
    }
    const sort = JSON.stringify(this.#sort);
    if (this.#sorted?.sort !== sort) {
      this.#sorted = { sort, rows: sortRows(this.#rows, this.#columns, this.#sort) };
    }
    const query = this.query;
    const matching = filterRows(this.#sorted.rows, this.#columns, query);
    this.#page = Math.min(this.#page, pageCount(matching.length, query.pageSize));
    this.#setResult(slicePage(matching, this.#page, query.pageSize), matching.length, query);
  }

  #setResult(rows: ReadonlyArray<object>, total: number, query: Query): void {
    this.#view = rows;
    this.#viewKeys = keysOf(rows, this.rowId, '');
    this.#total = total;
    this.#totalFor = filterKey(query);
    // Only a part of the rows is known with a source, so columns only get wider.
    if (this.#source) this.#growWidths();
  }

  /** The total, if it belongs to the current search and filters. */
  #knownTotal(): number | null {
    return this.#totalFor === filterKey(this.query) ? this.#total : null;
  }

  #choicesFor(column: Column): Choice[] {
    if (column.choices) return choicesOf(column);
    // Without a list, the choices are the values that occur.
    const rows = this.#source ? this.#view : this.#rows;
    const values = new Set<string>();
    for (const row of rows) {
      const value = valueOf(row, column.field);
      if (!isEmpty(value)) values.add(String(value));
    }
    return [...values].sort(new Intl.Collator('en').compare).map((value) => ({ value }));
  }

  // Rendering

  #render(): void {
    const focused = this.#shadow.activeElement as HTMLElement | null;

    this.#renderToolbar();
    this.#renderHeadingStates();
    this.#renderBody();
    this.#renderFooter();
    this.#announce();

    // Keep the focus inside the table when the focused element is gone or disabled.
    if (!focused) return;
    if (focused === this.#first || focused === this.#previous || focused === this.#next || focused === this.#last) {
      if ((focused as HTMLButtonElement).disabled) {
        const other = focused === this.#next || focused === this.#last ? this.#previous : this.#next;
        (other.disabled ? this.#sizeSelect : other).focus();
      }
    } else if (!focused.isConnected && !this.#shadow.activeElement) {
      this.#viewport.focus({ preventScroll: true });
    }
  }

  #renderHeader(): void {
    this.#closePanel(false);
    this.#rendered.clear();
    this.#neededWidths = null;
    const openColumn = this.#nested !== null;

    this.#cols.replaceChildren(
      ...(openColumn ? [h('col')] : []),
      ...this.#columns.map(() => h('col')),
    );
    this.#head.replaceChildren(
      h(
        'tr',
        {},
        openColumn ? createOpenHeading() : null,
        ...this.#columns.map((column) => createHeading(column, 0, true)),
      ),
    );
  }

  #columnCount(): number {
    return this.#columns.length + (this.#nested ? 1 : 0);
  }

  #renderToolbar(): void {
    const chips = this.#columns.flatMap((column) => {
      const filter = this.#filters.get(column.field);
      return filter ? [{ field: column.field, text: describeFilter(column, filter, this.#choicesFor(column)) }] : [];
    });
    const signature = JSON.stringify(chips);
    if (this.#chips.dataset['signature'] !== signature) {
      this.#chips.dataset['signature'] = signature;
      this.#chips.replaceChildren(
        ...chips.map(({ field, text }) =>
          h(
            'li',
            {},
            h(
              'button',
              { type: 'button', class: 'chip', 'data-field': field, 'aria-label': `Remove filter ${text}` },
              h('span', {}, text),
              icon('remove'),
            ),
          ),
        ),
      );
    }
    this.#chips.hidden = chips.length === 0;
    this.#clear.hidden = this.#search === '' && this.#filters.size === 0;
  }

  #renderHeadingStates(): void {
    for (const heading of this.#head.querySelectorAll('th[data-field]')) {
      const field = heading.getAttribute('data-field') as string;
      showSort(heading, this.#sort?.field === field ? this.#sort.direction : null);
      const button = heading.querySelector('.filter');
      const active = this.#filters.has(field);
      button?.classList.toggle('active', active);
      const header = heading.getAttribute('aria-label');
      button?.setAttribute('aria-label', active ? `Filter ${header} (active)` : `Filter ${header}`);
    }
  }

  #renderBody(): void {
    const state: State | null =
      this.#phase !== 'ready' ? this.#phase : this.#view.length === 0 && this.#columns.length > 0 ? 'empty' : null;

    this.#table.setAttribute('aria-busy', String(state === 'loading'));
    // The table keeps its height while it loads, so the page does not jump.
    if (state !== 'loading') this.#viewport.style.minHeight = '';
    else if (!this.#viewport.style.minHeight) this.#viewport.style.minHeight = `${this.#viewport.offsetHeight}px`;
    this.#renderState(state);

    if (state) {
      this.#rendered.clear();
      this.#detailObserver?.disconnect();
      this.#body.replaceChildren();
      this.#setRowCount(null);
      this.#applyWidths();
      return;
    }
    this.#renderRows(true);
    this.#applyWidths();
  }

  #renderState(state: State | null): void {
    const filtering = this.#search !== '' || this.#filters.size > 0;
    const kind = state === 'empty' && filtering ? 'empty-filtered' : state;
    if ((this.#stateElement?.dataset['kind'] ?? null) === kind) return;
    this.#stateElement?.remove();
    this.#stateElement = null;
    if (!state) return;

    const title = (text: string) => h('p', { class: 'title' }, text);
    let element: HTMLDivElement;
    if (state === 'loading') {
      element = h(
        'div',
        { class: 'state loading', 'data-testid': 'table-loading' },
        h('div', { class: 'spinner', 'aria-hidden': 'true' }),
        h('p', {}, 'Loading'),
      );
    } else if (state === 'empty') {
      element = h(
        'div',
        { class: 'state', 'data-testid': 'table-empty' },
        title('Nothing found'),
        h('p', {}, filtering ? 'No rows match the search and the filters.' : 'There are no rows.'),
      );
    } else {
      element = h(
        'div',
        { class: 'state', 'data-testid': 'table-error', role: 'alert' },
        title('The rows could not be loaded'),
        h('p', {}, 'Check the connection and try again.'),
        h('button', { type: 'button', class: 'retry', 'data-testid': 'table-retry' }, 'Try again'),
      );
    }
    element.dataset['kind'] = kind as string;
    this.#stateElement = element;
    this.#viewport.append(element);
  }

  /** Renders the rows of the page, or with many rows those in view. */
  #renderRows(force = false, measured = false): void {
    const rows = this.#view;
    const count = rows.length;
    // While an update is pending, the headings and the rows do not belong together.
    if (this.#phase !== 'ready' || count === 0 || this.#headerStale) return;

    const virtual = count > VIRTUAL_ABOVE;
    if (!virtual && !force) return;

    const extras = virtual ? this.#extras() : [];
    let start = 0;
    let end = count;
    if (virtual) {
      const top = this.#viewport.scrollTop;
      // Before the first rows are in place, the viewport has no height yet.
      const height = Math.max(this.#viewport.clientHeight, Math.min(window.innerHeight, 600));
      const first = indexAt(top, count, this.#rowHeight, extras);
      const last = indexAt(top + height, count, this.#rowHeight, extras);
      if (!force && first >= this.#range[0] && last < this.#range[1]) return;
      start = Math.max(0, first - OVERSCAN);
      end = Math.min(count, last + 1 + OVERSCAN);
    }
    this.#range = [start, end];

    // Besides the rows in view, the nearest row with something to open on either side is
    // rendered, so that the Tab key can get to it however far away it is.
    const indices = Array.from({ length: end - start }, (_, offset) => start + offset);
    const before = this.#openableRow(start - 1, -1);
    const after = this.#openableRow(end, 1);
    if (before !== null) indices.unshift(before);
    if (after !== null) indices.push(after);

    const wanted: HTMLTableRowElement[] = [];
    const rendered = new Map<string, RenderedRow>();
    let next = 0;
    // Takes the place of the rows that are left out before the row at `index`.
    const skipTo = (index: number) => {
      if (index <= next) return;
      const height = offsetOf(index, this.#rowHeight, extras) - offsetOf(next, this.#rowHeight, extras);
      wanted.push(this.#spacer(height));
    };

    this.#detailObserver?.disconnect();
    for (const index of indices) {
      skipTo(index);
      next = index + 1;
      const row = rows[index] as object;
      const key = this.#viewKeys[index] as string;

      let entry = this.#rendered.get(key);
      if (entry?.row !== row) {
        const element = createRow(row, this.#columns, 0, rowIdOf(row, this.rowId), this.#nested);
        entry = { row, element, detail: null };
        this.#viewState.keys.set(element, key);
      }

      const nested = this.#nested;
      const open = nested !== null && this.#open.has(key) && childRows(row, nested).length > 0;
      if (!open) entry.detail = null;
      else {
        const name = rowName(row, this.#columns, this.rowId);
        entry.detail ??= createDetail(this.#viewState, nested, row, key, name, 1, this.#columnCount());
      }
      showOpen(entry.element, entry.detail);

      // A screen reader has to be told where a row is when not all rows are there.
      const place = virtual ? index + extras.filter((extra) => extra.index < index).length + 2 : null;
      setAttributes(entry.element, { 'aria-rowindex': place });
      wanted.push(entry.element);
      if (entry.detail) {
        setAttributes(entry.detail, { 'aria-rowindex': place === null ? null : place + 1 });
        wanted.push(entry.detail);
      }
      rendered.set(key, entry);
    }
    skipTo(count);
    this.#rendered = rendered;

    const focused = this.#shadow.activeElement as HTMLElement | null;
    const findAgain = focused && this.#body.contains(focused) ? this.#rememberButton(focused) : null;
    reconcile(this.#body, wanted);
    if (findAgain && focused !== this.#shadow.activeElement) {
      // The row with the focus has moved, was rendered anew, or is gone.
      (focused?.isConnected ? focused : (findAgain() ?? this.#viewport)).focus({ preventScroll: true });
    }
    this.#setRowCount(virtual ? count + extras.length + 1 : null);

    if (virtual) {
      for (const entry of rendered.values()) {
        const box = entry.detail?.querySelector('.detail-box');
        if (box) this.#detailObserver?.observe(box);
      }
      // Once more if the heights were not as expected, but never over and over.
      if (this.#measure() && !measured) this.#renderRows(true, true);
    }
  }

  /** The nearest row from `from`, going in the direction of `step`, that has something to open. */
  #openableRow(from: number, step: 1 | -1): number | null {
    const nested = this.#nested;
    if (!nested) return null;
    for (let index = from; index >= 0 && index < this.#view.length; index += step) {
      if (childRows(this.#view[index] as object, nested).length > 0) return index;
    }
    return null;
  }

  /**
   * Returns how to find a button of the rows again after they have been rendered anew:
   * the button that opens the same row, or sorts the same column of the same nested table.
   */
  #rememberButton(button: Element): () => HTMLElement | null {
    const { keys, nestedViews } = this.#viewState;
    if (button.classList.contains('open')) {
      const key = keys.get(button.closest('tr') as Element);
      return () => {
        const row = [...this.#body.querySelectorAll('tr.row')].find((candidate) => keys.get(candidate) === key);
        return row?.querySelector<HTMLElement>('.open') ?? null;
      };
    }
    const tableKey = nestedViews.get(button.closest('table') as Element)?.key;
    const field = button.closest('th')?.getAttribute('data-field') ?? '';
    return () => {
      const table = [...this.#body.querySelectorAll('table')].find((candidate) => nestedViews.get(candidate)?.key === tableKey);
      return table?.querySelector<HTMLElement>(`th[data-field="${CSS.escape(field)}"] .sort`) ?? null;
    };
  }

  /** The number of rows with the heading, when not all of them are in the page. */
  #setRowCount(count: number | null): void {
    setAttributes(this.#table, { 'aria-rowcount': count });
    const headingRow = this.#head.firstElementChild;
    if (headingRow) setAttributes(headingRow, { 'aria-rowindex': count === null ? null : 1 });
  }

  /** An empty row that takes the place of rows that are not rendered. */
  #spacer(height: number): HTMLTableRowElement {
    const cell = h('td', { colspan: this.#columnCount() });
    cell.style.height = `${height}px`;
    return h('tr', { class: 'spacer', 'aria-hidden': 'true' }, cell);
  }

  /** The nested tables that are open on this page, with their heights. */
  #extras(): Extra[] {
    const nested = this.#nested;
    if (!nested || this.#open.size === 0) return [];
    return this.#viewKeys.flatMap((key, index) => {
      if (!this.#open.has(key)) return [];
      const children = childRows(this.#view[index] as object, nested).length;
      if (children === 0) return [];
      // Until a nested table has been rendered once, its height is a guess.
      return [{ index, height: this.#detailHeights.get(key) ?? (children + 1) * 34 + 26 }];
    });
  }

  /** Reads the real heights. Returns true when they were not what they were thought to be. */
  #measure(): boolean {
    let changed = false;
    const rows = [...this.#body.querySelectorAll(':scope > .row')];
    const sum = rows.reduce((total, row) => total + row.getBoundingClientRect().height, 0);
    const height = sum / (rows.length || 1);
    if (height > 0 && Math.abs(height - this.#rowHeight) > 0.1) {
      this.#rowHeight = height;
      changed = true;
    }
    for (const [key, entry] of this.#rendered) {
      const detail = entry.detail?.getBoundingClientRect().height ?? 0;
      if (detail > 0 && Math.abs(detail - (this.#detailHeights.get(key) ?? 0)) > 0.5) {
        this.#detailHeights.set(key, detail);
        changed = true;
      }
    }
    return changed;
  }

  #onDetailResize(): void {
    if (this.#view.length > VIRTUAL_ABOVE && this.#measure()) this.#renderRows(true);
  }

  #onResize(): void {
    if (this.#viewport.clientWidth !== this.#viewportWidth) this.#applyWidths();
    this.#renderRows();
    this.#positionPanel();
  }

  #growWidths(): void {
    const before = this.#neededWidths;
    if (!before) return;
    const needed = neededWidths(this.#columns, this.#view, textMeasure(this));
    this.#neededWidths = needed.map((width, index) => Math.max(width, before[index] ?? 0));
  }

  #applyWidths(): void {
    const openColumn = this.#nested ? OPEN_COLUMN_WIDTH : 0;
    this.#viewportWidth = this.#viewport.clientWidth;
    const available = this.#viewportWidth - openColumn;
    if (available <= 0 || this.#columns.length === 0 || this.#headerStale) return;

    const rows = this.#source ? this.#view : this.#rows;
    // With a source, wait for rows before the widths are worked out.
    if (!this.#neededWidths && rows.length > 0) {
      this.#neededWidths = neededWidths(this.#columns, rows, textMeasure(this));
    }
    const needed = this.#neededWidths ?? neededWidths(this.#columns, rows, textMeasure(this));
    const widths = spreadWidths(needed, available);
    const preferred = openColumn + needed.reduce((sum, width) => sum + width, 0);
    this.#preferredWidth.style.setProperty('--piece', `${Math.ceil(preferred / WIDTH_PIECES)}px`);

    const cols = [...this.#cols.children] as HTMLTableColElement[];
    if (openColumn) (cols.shift() as HTMLTableColElement).style.width = `${openColumn}px`;
    cols.forEach((col, index) => (col.style.width = `${widths[index]}px`));
    this.#table.style.minWidth = `${openColumn + widths.reduce((sum, width) => sum + width, 0)}px`;
  }

  #renderFooter(): void {
    const total = this.#knownTotal();
    const size = this.#pageSize === 'all' ? null : this.#pageSize;

    if (total === null) {
      this.#pageInfo.textContent = '';
      this.#pageInfo.removeAttribute('data-total');
    } else {
      this.#pageInfo.textContent = this.#rangeText(total, '–');
      this.#pageInfo.setAttribute('data-total', String(total));
    }

    const pages = total === null ? 1 : pageCount(total, size);
    this.#first.disabled = this.#previous.disabled = total === null || this.#page <= 1;
    this.#next.disabled = this.#last.disabled = total === null || this.#page >= pages;
    this.#sizeSelect.value = String(this.#pageSize);
  }

  #rangeText(total: number, between: string): string {
    const size = this.#pageSize === 'all' ? total : this.#pageSize;
    const from = total === 0 ? 0 : (this.#page - 1) * size + 1;
    const to = Math.min(total, this.#page * size);
    return `${formatNumber(from)}${between}${formatNumber(to)} of ${formatNumber(total)}`;
  }

  /** Tells screen reader users what came of their last change. */
  #announce(): void {
    if (this.#announcement === null) return;
    // Only said when the answer takes so long that the wait is noticed.
    if (this.#phase === 'loading') return this.#say('Loading');
    const announcement = this.#announcement;
    this.#announcement = null;
    // The error state is an alert of its own.
    if (this.#phase === 'error') return clearTimeout(this.#announceTimer);
    const total = this.#total ?? 0;
    const result = total === 0 ? 'Nothing found' : `Rows ${this.#rangeText(total, ' to ')}`;
    this.#say([announcement, result].filter(Boolean).join(' '));
  }

  /** Has a screen reader read a text, once the user has stopped making changes for a moment. */
  #say(text: string): void {
    clearTimeout(this.#announceTimer);
    this.#announceTimer = setTimeout(() => (this.#live.textContent = text), ANNOUNCE_DELAY);
  }

  #applyLabel(): void {
    this.#table.setAttribute('aria-label', this.label);
    this.#viewport.setAttribute('aria-label', `${this.label}, scrollable`);
  }

  // Actions

  #pageButton(testId: string, label: string, text: string): HTMLButtonElement {
    return h('button', { type: 'button', 'data-testid': testId, 'aria-label': label, title: label }, text);
  }

  #onClick(event: Event): void {
    const target = event.target as Element;
    const button = target.closest('button');

    if (!button) {
      // Anywhere on a heading sorts.
      const heading = target.closest('th[data-testid="header"]');
      if (heading) this.#toggleSort(heading);
    } else if (button.classList.contains('sort')) {
      this.#toggleSort(button.closest('th') as Element);
    } else if (button.classList.contains('filter')) {
      this.#togglePanel(button);
    } else if (button.classList.contains('open')) {
      this.#toggleOpen(button);
    } else if (button.classList.contains('chip')) {
      this.#removeFilter(button);
    } else if (button === this.#clear) {
      this.#clearAll();
    } else if (button === this.#first) {
      this.#goTo(1);
    } else if (button === this.#previous) {
      this.#goTo(this.#page - 1);
    } else if (button === this.#next) {
      this.#goTo(this.#page + 1);
    } else if (button === this.#last) {
      this.#goTo(pageCount(this.#total ?? 0, this.query.pageSize));
    } else if (button.classList.contains('retry')) {
      this.#retry();
    }
  }

  /** Ascending, then descending, then the original order. */
  #toggleSort(heading: Element): void {
    const field = heading.getAttribute('data-field') as string;
    const table = heading.closest('table') as HTMLTableElement;
    const view = this.#viewState.nestedViews.get(table);
    const current = view ? this.#nestedSorts.get(view.key) : this.#sort;

    const next: Sort | null =
      current?.field !== field
        ? { field, direction: 'asc' }
        : current.direction === 'asc'
          ? { field, direction: 'desc' }
          : null;

    const header = heading.getAttribute('aria-label');
    const announcement = next
      ? `Sorted by ${header}, ${next.direction === 'asc' ? 'ascending' : 'descending'}.`
      : 'Original order.';

    if (view) {
      if (next) this.#nestedSorts.set(view.key, next);
      else this.#nestedSorts.delete(view.key);
      view.update();
      this.#say(`${table.getAttribute('aria-label')}: ${announcement}`);
      return;
    }

    this.#sort = next;
    this.#changed({ announcement });
  }

  #toggleOpen(button: Element): void {
    const row = button.closest('tr') as HTMLTableRowElement;
    const key = this.#viewState.keys.get(row) as string;
    if (!this.#open.delete(key)) this.#open.add(key);

    const view = this.#viewState.nestedViews.get(row.closest('table') as HTMLTableElement);
    if (view) view.update();
    else this.#renderRows(true);
  }

  #removeFilter(chip: Element): void {
    const chips = [...this.#chips.querySelectorAll('button')];
    const index = chips.indexOf(chip as HTMLButtonElement);
    this.#closePanel(false);
    this.#filters.delete(chip.getAttribute('data-field') as string);
    this.#changed();
    const remaining = this.#chips.querySelectorAll('button');
    (remaining[Math.min(index, remaining.length - 1)] ?? this.#searchInput).focus();
  }

  #clearAll(): void {
    this.#closePanel(false);
    this.#search = '';
    this.#searchInput.value = '';
    this.#filters.clear();
    this.#changed();
    this.#searchInput.focus();
  }

  #goTo(page: number): void {
    this.#page = Math.max(1, page);
    this.#changed({ keepPage: true });
  }

  #retry(): void {
    this.#viewport.focus({ preventScroll: true });
    this.dispatchEvent(new CustomEvent('retry', { bubbles: true, composed: true }));
    if (this.#source) this.#load();
  }

  // The filter of a column

  #togglePanel(button: HTMLElement): void {
    const field = button.closest('th')?.getAttribute('data-field');
    const column = this.#columns.find((candidate) => candidate.field === field);
    if (!column) return;
    const wasOpen = this.#panel?.field === field;
    this.#closePanel(wasOpen);
    if (wasOpen) return;

    const panel = createFilterPanel(
      column,
      this.#filters.get(column.field),
      this.#choicesFor(column),
      (filter, typing) => this.#setFilter(column.field, filter, typing),
    );
    // Leaving the panel with the Tab key leads back to the button that opened it.
    const guards = [0, 1].map(() => h('span', { class: 'sr-only', tabindex: '0' }));
    guards.forEach((guard) => guard.addEventListener('focus', () => this.#closePanel(true)));
    panel.prepend(guards[0] as HTMLElement);
    panel.append(guards[1] as HTMLElement);

    this.#panels.append(panel);
    panel.showPopover?.();
    button.setAttribute('aria-expanded', 'true');

    const listeners = new AbortController();
    this.#panel = { field: column.field, element: panel, button, listeners };
    this.#positionPanel();
    panel.querySelector('input')?.focus({ preventScroll: true });

    const options = { capture: true, signal: listeners.signal };
    const closeWhenOutside = (event: Event) => {
      const path = event.composedPath();
      if (!path.includes(panel) && !path.includes(button)) this.#closePanel(false);
    };
    const onKey = (event: KeyboardEvent) => {
      if (event.key !== 'Escape') return;
      event.preventDefault();
      event.stopPropagation();
      this.#closePanel(true);
    };
    document.addEventListener('pointerdown', closeWhenOutside, options);
    // Focus that moves within the shadow root is not reported to the document.
    document.addEventListener('focusin', closeWhenOutside, options);
    this.#shadow.addEventListener('focusin', closeWhenOutside, options);
    document.addEventListener('keydown', onKey, options);
    window.addEventListener('scroll', () => this.#positionPanel(), { ...options, passive: true });
    window.addEventListener('resize', () => this.#positionPanel(), options);
  }

  #closePanel(returnFocus: boolean): void {
    const panel = this.#panel;
    if (!panel) return;
    this.#panel = null;
    panel.listeners.abort();
    panel.button.setAttribute('aria-expanded', 'false');
    if (returnFocus) panel.button.focus({ preventScroll: true });
    panel.element.remove();
  }

  #positionPanel(): void {
    if (!this.#panel) return;
    const { element, button } = this.#panel;
    const anchor = button.getBoundingClientRect();
    const host = this.getBoundingClientRect();
    const width = element.offsetWidth;
    const height = element.offsetHeight;
    const pageWidth = document.documentElement.clientWidth;

    let left = anchor.left - 4;
    if (left + width > Math.min(host.right, pageWidth) - 4) left = anchor.right + 4 - width;
    left = Math.max(8, Math.min(left, pageWidth - width - 8));

    let top = anchor.bottom + 6;
    if (top + height > window.innerHeight - 8 && anchor.top - height - 6 > 8) top = anchor.top - height - 6;

    element.style.left = `${left}px`;
    element.style.top = `${top}px`;
  }
}
