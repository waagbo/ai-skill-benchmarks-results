import { Body } from './body.js';
import { element } from './dom.js';
import { FilterPanel } from './filter-panel.js';
import { describeFilter, formatCount, formatDate, formatNumber, formatValue } from './format.js';
import { Engine, isActive, toDate, toNumber, toText, valueOf } from './query.js';
import { fillNested, headerRow, nestedContexts, nextSort, showSort, type TableConfig } from './render.js';
import { styles } from './styles.js';
import type { Column, DataSource, Filter, Filters, NestedTable, PageSize, Query, StatusOption } from './types.js';

/** How long a data source is left alone while the user is still typing. */
const TYPING_DELAY = 200;
/** A screen reader is told about loading only when it takes this long. */
const ANNOUNCE_LOADING_AFTER = 500;
const PAGE_SIZES: readonly PageSize[] = [10, 25, 50, 100, 'all'];
const PROPERTIES = ['columns', 'rows', 'nested', 'rowKey', 'dataSource', 'loading', 'error', 'pageSize'] as const;

type Status = 'ready' | 'loading' | 'error';
type StateKind = 'loading' | 'empty' | 'error' | null;

interface View<Row> {
  status: Status;
  /** The rows of the current page. */
  rows: readonly Row[];
  /** `null` while it is not known how many rows match the search and the filters. */
  total: number | null;
}

// Lets the module be imported where there is no DOM, such as when rendering React on a server.
const Base: typeof HTMLElement = typeof HTMLElement === 'undefined' ? (class {} as typeof HTMLElement) : HTMLElement;

function pageCount(total: number, pageSize: PageSize): number {
  return pageSize === 'all' ? 1 : Math.max(1, Math.ceil(total / pageSize));
}

function toPageSize(value: unknown): PageSize {
  if (value === 'all') return 'all';
  const size = Number(value);
  return Number.isInteger(size) && size > 0 ? size : 25;
}

export class DataTableElement<Row extends object = object> extends Base {
  static readonly observedAttributes = ['page-size', 'label', 'loading'];

  #columns: readonly Column[] = [];
  #nested: NestedTable | null = null;
  /** What the columns and nested tables said when they were set. */
  #columnsGiven = '[]';
  #nestedGiven = 'null';
  #rowKey = 'id';
  #rows: readonly Row[] = [];
  /** Until there are rows, or a data source, there is nothing to report about them. */
  #rowsGiven = false;
  #source: DataSource<Row> | null = null;
  #loading = false;
  #failed = false;
  #query: Query = { search: '', filters: {}, sort: null, page: 1, pageSize: 25 };

  // Rows in the browser.
  #engine: Engine<Row> | null = null;
  #matches: Row[] = [];
  #matchesKey: string | null = null;

  // Rows from a data source.
  #serverRows: readonly Row[] = [];
  #serverTotal: number | null = null;
  /** The search and filters that `#serverTotal` belongs to. */
  #totalKey = '';
  #serverStatus: Status = 'loading';
  #request: AbortController | null = null;
  #timer: ReturnType<typeof setTimeout> | undefined;
  #needsLoad = false;
  readonly #seen = new Map<string, Set<string>>();

  // Rendering.
  #scheduled = false;
  #headChanged = true;
  #chipsKey = '';
  #sizerSource: readonly Row[] | null = null;
  #stateKind: StateKind = null;
  #stateKey = '';
  #announceChange = false;
  #loadingAnnouncement: ReturnType<typeof setTimeout> | undefined;
  #panel: FilterPanel | null = null;
  #listeners: AbortController | null = null;
  #resizes: ResizeObserver | null = null;

  readonly #root: ShadowRoot;
  readonly #body: Body;
  readonly #search: HTMLInputElement;
  readonly #chips: HTMLDivElement;
  readonly #clear: HTMLButtonElement;
  readonly #scroller: HTMLDivElement;
  readonly #table: HTMLTableElement;
  readonly #head: HTMLTableSectionElement;
  readonly #sizer: HTMLTableSectionElement;
  readonly #info: HTMLParagraphElement;
  readonly #size: HTMLSelectElement;
  readonly #pager: Record<'first' | 'previous' | 'next' | 'last', HTMLButtonElement>;
  readonly #live: HTMLParagraphElement;

  constructor() {
    super();
    this.#root = this.attachShadow({ mode: 'open' });
    const sheet = new CSSStyleSheet();
    sheet.replaceSync(styles);
    this.#root.adoptedStyleSheets = [sheet];

    this.#search = element('input', {
      type: 'search',
      class: 'search',
      part: 'search',
      placeholder: 'Search',
      'aria-label': 'Search',
      autocomplete: 'off',
      spellcheck: 'false',
      'data-testid': 'search',
    });
    this.#chips = element('div', { class: 'chips', role: 'group', 'aria-label': 'Active filters' });
    this.#clear = element('button', { type: 'button', class: 'clear', 'data-testid': 'filter-clear' }, 'Clear all');
    this.#clear.hidden = true;

    this.#head = element('thead');
    this.#sizer = element('tbody', { class: 'sizer', 'aria-hidden': 'true' });
    const tbody = element('tbody');
    this.#table = element('table', { part: 'table' }, this.#head, this.#sizer, tbody);
    this.#scroller = element('div', { class: 'scroller', part: 'scroller' }, this.#table);
    this.#body = new Body(this.#table, tbody, this.#scroller);

    this.#info = element('p', { class: 'info', 'data-testid': 'page-info' });
    this.#size = element('select', { 'data-testid': 'page-size' });
    const pageButton = (name: string, label: string, text: string) =>
      element('button', { type: 'button', 'aria-label': label, title: label, 'data-testid': `page-${name}` }, text);
    this.#pager = {
      first: pageButton('first', 'First page', '«'),
      previous: pageButton('previous', 'Previous page', '‹'),
      next: pageButton('next', 'Next page', '›'),
      last: pageButton('last', 'Last page', '»'),
    };
    this.#live = element('p', { class: 'sr-only', role: 'status' });

    this.#root.append(
      element(
        'div',
        { class: 'card', part: 'container' },
        element('div', { class: 'toolbar', part: 'toolbar' }, this.#search, this.#chips, this.#clear),
        this.#scroller,
        element(
          'div',
          { class: 'footer', part: 'footer' },
          this.#info,
          element(
            'div',
            { class: 'controls' },
            element('label', { class: 'size' }, 'Rows per page', this.#size),
            element('div', { class: 'pager', role: 'group', 'aria-label': 'Pages' }, ...Object.values(this.#pager)),
          ),
        ),
      ),
      this.#live,
    );

    this.#listen(tbody);
  }

  #listen(tbody: HTMLTableSectionElement): void {
    this.#search.addEventListener('input', () => this.#change({ search: this.#search.value }, true));
    this.#clear.addEventListener('click', () => {
      this.clearFilters();
      this.#search.focus();
    });
    this.#chips.addEventListener('click', event => {
      const chip = (event.target as Element).closest('button')?.parentElement;
      if (!chip) return;
      const position = [...this.#chips.children].indexOf(chip);
      const filters = { ...this.#query.filters };
      delete filters[chip.dataset['filter']!];
      this.#change({ filters }, false);
      // The button is gone: go on to the next filter, or back to the search.
      const next = this.#chips.children[Math.min(position, this.#chips.children.length - 1)];
      (next?.querySelector('button') ?? this.#search).focus();
    });
    this.#head.addEventListener('click', event => {
      const button = (event.target as Element).closest('button');
      const field = button?.closest('th')?.dataset['field'];
      if (!button || field === undefined) return;
      if (button.classList.contains('sort')) this.#change({ sort: nextSort(this.#query.sort, field) }, false);
      else this.#togglePanel(button, field);
    });
    tbody.addEventListener('click', event => {
      const button = (event.target as Element).closest('button');
      if (button?.classList.contains('open')) this.#body.toggle(button.closest('tr')!);
      else if (button?.classList.contains('sort')) this.#sortNested(button);
    });
    this.#size.addEventListener('change', () => this.#change({ pageSize: toPageSize(this.#size.value) }, false));
    this.#pager.first.addEventListener('click', () => this.#change({ page: 1 }, false));
    this.#pager.previous.addEventListener('click', () => this.#change({ page: this.#query.page - 1 }, false));
    this.#pager.next.addEventListener('click', () => this.#change({ page: this.#query.page + 1 }, false));
    this.#pager.last.addEventListener('click', () => {
      const total = this.#view().total;
      if (total !== null) this.#change({ page: pageCount(total, this.#query.pageSize) }, false);
    });
    this.#scroller.addEventListener('scroll', () => this.#followScroll(), { passive: true });
  }

  // Properties

  get columns(): readonly Column[] {
    return this.#columns;
  }
  set columns(value: readonly Column[] | null | undefined) {
    const columns = value ?? [];
    // Frameworks often hand over an equal but new array: that must not close an open filter.
    const given = JSON.stringify(columns);
    if (given === this.#columnsGiven) return;
    this.#columnsGiven = given;
    this.#columns = columns;
    this.#headChanged = true;
    this.#sizerSource = null;
    this.#forgetMatches();
    this.#dropUnknown();
    this.#invalidate();
  }

  /** All rows, for searching, filtering, sorting and paging in the browser. */
  get rows(): readonly Row[] {
    return this.#rows;
  }
  // `null` means "not there yet": the table then reports neither rows nor their absence.
  set rows(value: readonly Row[] | null | undefined) {
    this.#rowsGiven = value !== null && value !== undefined;
    this.#rows = value ?? [];
    this.#sizerSource = null;
    this.#forgetMatches();
    this.#invalidate();
  }

  get nested(): NestedTable | null {
    return this.#nested;
  }
  set nested(value: NestedTable | null | undefined) {
    const nested = value ?? null;
    const given = JSON.stringify(nested);
    if (given === this.#nestedGiven) return;
    this.#nestedGiven = given;
    this.#nested = nested;
    this.#headChanged = true;
    this.#invalidate();
  }

  /** The property that identifies a row. */
  get rowKey(): string {
    return this.#rowKey;
  }
  set rowKey(value: string | null | undefined) {
    if ((value || 'id') === this.#rowKey) return;
    this.#rowKey = value || 'id';
    this.#headChanged = true;
    this.#invalidate();
  }

  /** Set this to get one page at a time from a server. `rows` is then ignored. */
  get dataSource(): DataSource<Row> | null {
    return this.#source;
  }
  set dataSource(value: DataSource<Row> | null | undefined) {
    const source = value ?? null;
    if (source === this.#source) return;
    this.#cancel();
    this.#source = source;
    this.#seen.clear();
    this.#serverRows = [];
    this.#serverTotal = null;
    this.#totalKey = '';
    this.#serverStatus = 'loading';
    this.#needsLoad = source !== null;
    this.#sizerSource = null;
    this.#forgetMatches();
    this.#invalidate();
  }

  /** For rows in the browser: shows that they are on their way. */
  get loading(): boolean {
    return this.#loading;
  }
  set loading(value: boolean | null | undefined) {
    this.#loading = Boolean(value);
    this.#invalidate();
  }

  /** For rows in the browser: shows that they could not be fetched. */
  get error(): boolean {
    return this.#failed;
  }
  set error(value: boolean | null | undefined) {
    this.#failed = Boolean(value);
    this.#invalidate();
  }

  get pageSize(): PageSize {
    return this.#query.pageSize;
  }
  set pageSize(value: PageSize | null | undefined) {
    this.#change({ pageSize: toPageSize(value) }, false);
  }

  /** A copy of the current search, filters, sort order and page. */
  get query(): Query {
    return structuredClone(this.#query);
  }

  // Methods

  /** Changes what is shown. A change of anything but the page goes to the first page. */
  setQuery(changes: Partial<Query>): void {
    const given = Object.entries(changes).filter(([, value]) => value !== undefined);
    this.#change(structuredClone(Object.fromEntries(given)), false);
  }

  /** Removes the search text and all filters. */
  clearFilters(): void {
    this.#change({ search: '', filters: {} }, false);
  }

  /** Asks the data source again, or reads `rows` again after they were changed in place. */
  reload(): void {
    this.#forgetMatches();
    this.#sizerSource = null;
    this.#body.reset(this.#config());
    if (this.#source) this.#load();
    this.#render();
  }

  // Lifecycle

  connectedCallback(): void {
    // A property set before the element was defined hides the accessor until it is set again.
    for (const name of PROPERTIES) {
      if (Object.prototype.hasOwnProperty.call(this, name)) {
        const self = this as unknown as Record<string, unknown>;
        const value = self[name];
        delete self[name];
        self[name] = value;
      }
    }
    this.#listeners?.abort();
    this.#listeners = new AbortController();
    const { signal } = this.#listeners;
    // For a table without a height limit, which scrolls with the page.
    document.addEventListener('scroll', () => this.#followScroll(), { signal, passive: true, capture: true });
    window.addEventListener('resize', () => this.#followScroll(), { signal });
    this.#resizes = new ResizeObserver(() => this.#afterResize());
    this.#resizes.observe(this.#scroller);
    this.#invalidate();
  }

  disconnectedCallback(): void {
    // Moving an element disconnects and connects it again at once.
    queueMicrotask(() => {
      if (this.isConnected) return;
      this.#listeners?.abort();
      this.#resizes?.disconnect();
      this.#closePanel(false);
      if (this.#source && this.#serverStatus === 'loading') {
        this.#cancel();
        this.#needsLoad = true;
      }
    });
  }

  attributeChangedCallback(name: string, _old: string | null, value: string | null): void {
    if (name === 'page-size' && value !== null) this.pageSize = toPageSize(value);
    else if (name === 'loading') this.loading = value !== null;
    else if (name === 'label') this.#invalidate();
  }

  // State

  #forgetMatches(): void {
    this.#engine = null;
    this.#matches = [];
    this.#matchesKey = null;
  }

  #filterKey(): string {
    return JSON.stringify([this.#query.search, this.#query.filters]);
  }

  /** Makes a query valid for the columns, with the filters in the order of the columns. */
  #normalize(query: Query): Query {
    const known = this.#columns.length > 0;
    let filters: Filters = {};
    if (known) {
      for (const column of this.#columns) {
        const filter = query.filters?.[column.field];
        if (filter && isActive(filter) && column.filterable !== false) filters[column.field] = filter;
      }
    } else {
      filters = query.filters ?? {};
    }
    const sortable = !known || this.#columns.some(column => column.field === query.sort?.field && column.sortable !== false);
    return {
      search: String(query.search ?? ''),
      filters,
      sort: query.sort && sortable ? { field: query.sort.field, direction: query.sort.direction } : null,
      page: Math.max(1, Math.trunc(query.page) || 1),
      pageSize: toPageSize(query.pageSize),
    };
  }

  #dropUnknown(): void {
    const next = this.#normalize(this.#query);
    if (JSON.stringify(next) === JSON.stringify(this.#query)) return;
    this.#query = next;
    if (this.#source) this.#needsLoad = true;
  }

  /** Every change of the search, filters, sort order or page goes through here. */
  #change(changes: Partial<Query>, typed: boolean): void {
    const next = this.#normalize({ ...this.#query, page: 1, ...changes });
    if (JSON.stringify(next) === JSON.stringify(this.#query)) return;
    this.#query = next;
    this.#announceChange = true;
    this.#scroller.scrollTop = 0;
    // A load that is still to start picks up the change by itself.
    if (this.#source && !this.#needsLoad) this.#load(typed ? TYPING_DELAY : 0);
    this.#render();
    this.dispatchEvent(new CustomEvent('querychange', { detail: this.query }));
  }

  #view(): View<Row> {
    if (this.#source) {
      return {
        status: this.#serverStatus,
        rows: this.#serverStatus === 'ready' ? this.#serverRows : [],
        total: this.#totalKey === this.#filterKey() ? this.#serverTotal : null,
      };
    }
    if (this.#loading) return { status: 'loading', rows: [], total: null };
    if (this.#failed) return { status: 'error', rows: [], total: null };
    if (!this.#rowsGiven) return { status: 'ready', rows: [], total: null };

    const { search, filters, sort, pageSize } = this.#query;
    const key = JSON.stringify([search, filters, sort]);
    if (key !== this.#matchesKey) {
      this.#engine ??= new Engine(this.#rows, this.#columns);
      this.#matches = this.#engine.run(search, filters, sort);
      this.#matchesKey = key;
    }
    const total = this.#matches.length;
    // There may be fewer rows than when the page was chosen.
    if (this.#rows.length > 0 && this.#query.page > pageCount(total, pageSize)) {
      this.#query.page = pageCount(total, pageSize);
      queueMicrotask(() => this.dispatchEvent(new CustomEvent('querychange', { detail: this.query })));
    }
    const start = pageSize === 'all' ? 0 : (this.#query.page - 1) * pageSize;
    const rows = pageSize === 'all' ? this.#matches : this.#matches.slice(start, start + pageSize);
    return { status: 'ready', rows, total };
  }

  // Data source

  #cancel(): void {
    clearTimeout(this.#timer);
    this.#request?.abort();
    this.#request = null;
  }

  /** Asks for the current page. Any answer still on its way is no longer wanted. */
  #load(delay = 0): void {
    this.#cancel();
    this.#serverStatus = 'loading';
    if (!this.isConnected) {
      this.#needsLoad = true;
      return;
    }
    this.#needsLoad = false;
    const request = new AbortController();
    this.#request = request;
    if (delay > 0) this.#timer = setTimeout(() => void this.#fetch(request), delay);
    else void this.#fetch(request);
  }

  async #fetch(request: AbortController): Promise<void> {
    const source = this.#source;
    if (!source) return;
    const query = this.query;
    const key = this.#filterKey();
    try {
      const result = await source({ ...query, signal: request.signal });
      if (request !== this.#request) return;
      if (!Array.isArray(result?.rows) || !Number.isInteger(result.total) || result.total < 0) {
        throw new TypeError('A data source must resolve to { rows: [], total: number }.');
      }
      this.#request = null;
      this.#totalKey = key;
      this.#serverTotal = result.total;
      const last = pageCount(result.total, query.pageSize);
      if (result.rows.length === 0 && result.total > 0 && query.page > last) {
        // Rows have disappeared on the server since the page was chosen.
        this.#query.page = last;
        this.#load();
      } else {
        this.#serverRows = result.rows;
        this.#serverStatus = 'ready';
        this.#remember(result.rows);
      }
      this.#render();
    } catch (error) {
      if (request !== this.#request) return;
      this.#request = null;
      this.#serverStatus = 'error';
      this.#render();
      this.dispatchEvent(new CustomEvent('loaderror', { detail: { error } }));
    }
  }

  // Rendering

  #invalidate(): void {
    if (this.#scheduled) return;
    this.#scheduled = true;
    queueMicrotask(() => {
      this.#scheduled = false;
      if (this.#source && this.#needsLoad && this.isConnected) this.#load();
      this.#render();
    });
  }

  #config(): TableConfig {
    return { columns: this.#columns, nested: this.#nested, rowKey: this.#rowKey };
  }

  #render(): void {
    const label = this.getAttribute('label');
    if (label) this.#table.setAttribute('aria-label', label);
    else this.#table.removeAttribute('aria-label');

    if (this.#headChanged) {
      this.#headChanged = false;
      this.#closePanel(false);
      this.#head.replaceChildren(...(this.#columns.length ? [headerRow(this.#config(), 0)] : []));
      this.#sizer.replaceChildren();
      this.#sizerSource = null;
      this.#chipsKey = '';
      this.#body.reset(this.#config());
    }

    const view = this.#view();
    const kind = this.#kindOf(view);
    // What the rows take now, so that the table keeps its height while the next ones load.
    const height = kind === 'loading' && this.#stateKind === null ? this.#scroller.offsetHeight - this.#head.offsetHeight : 0;

    this.#renderHead();
    this.#renderToolbar();
    this.#renderSizer(view);
    this.#body.show(this.#columns.length ? view.rows : []);
    this.#renderState(kind, height);
    this.#renderFooter(view);
    this.#announce(view);
    this.#makeScrollable(label);
  }

  #renderHead(): void {
    const header = this.#head.rows[0];
    if (!header) return;
    showSort(header, this.#query.sort);
    for (const button of header.querySelectorAll<HTMLButtonElement>('.filter')) {
      const cell = button.closest('th')!;
      const active = cell.dataset['field']! in this.#query.filters;
      button.classList.toggle('active', active);
      button.setAttribute('aria-label', `Filter ${cell.getAttribute('aria-label')}${active ? ' (active)' : ''}`);
    }
  }

  #renderToolbar(): void {
    const { search, filters } = this.#query;
    if (this.#search.value !== search) this.#search.value = search;
    this.#clear.hidden = search === '' && Object.keys(filters).length === 0;

    const chips: { field: string; text: string }[] = [];
    for (const column of this.#columns) {
      const filter = filters[column.field];
      if (filter) chips.push({ field: column.field, text: describeFilter(column, filter) });
    }
    const key = JSON.stringify(chips);
    if (key === this.#chipsKey) return;
    this.#chipsKey = key;
    this.#chips.replaceChildren(
      ...chips.map(({ field, text }) =>
        element(
          'span',
          { class: 'chip', part: 'chip', 'data-filter': field },
          element('span', { title: text }, text),
          element('button', { type: 'button', 'aria-label': `Remove filter ${text}` }, '✕'),
        ),
      ),
    );
  }

  /**
   * Collapsed rows with the widest values of every column. They give the columns their widths,
   * so that these do not change while scrolling or paging.
   */
  #renderSizer(view: View<Row>): void {
    const source = this.#source ? (view.status === 'ready' ? this.#serverRows : null) : this.#rows;
    // While loading, the widths stay as they were.
    if (source === null || source === this.#sizerSource) return;
    this.#sizerSource = source;

    const samples = this.#columns.map(column => widest(column, source));
    const rows: HTMLTableRowElement[] = [];
    for (let line = 0; line < 3; line++) {
      const row = element('tr');
      if (this.#nested) row.append(element('td', { class: 'open-column' }));
      this.#columns.forEach((column, index) => {
        const values = samples[index]!;
        // Drawn by the style sheet: a copy of a value must not be found as text in the table.
        const size = formatValue(column, values[Math.min(line, values.length - 1)]);
        const kind = column.type === 'number' ? 'number' : column.type === 'status' ? 'badge' : null;
        row.append(element('td', { class: kind, 'data-size': size }));
      });
      rows.push(row);
    }
    this.#sizer.replaceChildren(...rows);
  }

  #kindOf(view: View<Row>): StateKind {
    // Before the columns are set there is nothing to say anything about.
    if (this.#columns.length === 0) return null;
    if (view.status !== 'ready') return view.status;
    return view.total === 0 ? 'empty' : null;
  }

  #renderState(kind: StateKind, height: number): void {
    this.#stateKind = kind;
    this.#table.setAttribute('aria-busy', String(kind === 'loading'));
    const filtered = this.#query.search !== '' || Object.keys(this.#query.filters).length > 0;
    const key = `${kind}:${filtered}`;
    if (key === this.#stateKey) return;
    this.#stateKey = key;

    const previous = this.#scroller.querySelector(':scope > .state');
    const focused = previous?.contains(this.#root.activeElement);
    previous?.remove();
    if (kind !== null) {
      const node = element('div', { class: 'state', part: `state ${kind}`, 'data-testid': `table-${kind}` });
      if (kind === 'loading') {
        node.append(element('span', { class: 'spinner', 'aria-hidden': 'true' }), 'Loading');
        if (height > 0) node.style.minHeight = `${Math.max(190, height)}px`;
      } else if (kind === 'empty') {
        node.append(
          element('strong', {}, 'Nothing found'),
          element('span', {}, filtered ? 'No rows match the search and the filters.' : 'There are no rows.'),
        );
      } else {
        const retry = element('button', { type: 'button', 'data-testid': 'table-retry' }, 'Try again');
        retry.addEventListener('click', () => {
          this.dispatchEvent(new CustomEvent('retry'));
          if (this.#source) {
            this.#load();
            this.#announceChange = true;
            this.#render();
          }
        });
        node.setAttribute('role', 'alert');
        node.append(element('strong', {}, 'The rows could not be loaded'), element('span', {}, 'Check the connection and try again.'), retry);
      }
      this.#scroller.append(node);
    }
    // The retry button is gone: keep the keyboard in the table.
    if (focused) {
      this.#scroller.tabIndex = -1;
      this.#scroller.focus({ preventScroll: true });
    }
  }

  #renderFooter(view: View<Row>): void {
    const { page, pageSize } = this.#query;
    const total = this.#columns.length > 0 ? view.total : null;
    if (total === null) {
      this.#info.textContent = '';
      this.#info.removeAttribute('data-total');
    } else {
      const start = total === 0 ? 0 : pageSize === 'all' ? 1 : (page - 1) * pageSize + 1;
      const end = pageSize === 'all' ? total : Math.min(total, page * pageSize);
      this.#info.textContent = `${formatCount(start)}–${formatCount(end)} of ${formatCount(total)}`;
      this.#info.setAttribute('data-total', String(total));
    }

    const sizes = PAGE_SIZES.includes(pageSize) ? PAGE_SIZES : [...PAGE_SIZES, pageSize];
    if ([...this.#size.options].map(option => option.value).join() !== sizes.join()) {
      this.#size.replaceChildren(...sizes.map(size => element('option', { value: size }, size === 'all' ? 'All' : String(size))));
    }
    this.#size.value = String(pageSize);

    const focused = this.#root.activeElement;
    const atStart = total === null || page <= 1;
    const atEnd = total === null || page >= pageCount(total, pageSize);
    const { first, previous, next, last } = this.#pager;
    first.disabled = previous.disabled = atStart;
    next.disabled = last.disabled = atEnd;
    // A disabled button cannot keep the focus: move it to the button that leads back.
    if (focused instanceof HTMLButtonElement && focused.disabled && focused.closest('.pager')) {
      const fallback = focused === first || focused === previous ? next : previous;
      (fallback.disabled ? this.#size : fallback).focus();
    }
  }

  #announce(view: View<Row>): void {
    if (view.status === 'loading') {
      this.#loadingAnnouncement ??= setTimeout(() => (this.#live.textContent = 'Loading'), ANNOUNCE_LOADING_AFTER);
      return;
    }
    const loaded = this.#loadingAnnouncement !== undefined;
    clearTimeout(this.#loadingAnnouncement);
    this.#loadingAnnouncement = undefined;
    if (view.status !== 'ready' || (!this.#announceChange && !loaded)) return;
    this.#announceChange = false;

    const { sort } = this.#query;
    const column = sort && this.#columns.find(candidate => candidate.field === sort.field);
    const order = column ? `, sorted by ${column.header}, ${sort.direction === 'asc' ? 'ascending' : 'descending'}` : '';
    this.#live.textContent = view.total === 0 ? 'Nothing found' : `Rows ${this.#info.textContent}${order}`;
  }

  /** A scrolling area without a tab stop cannot be reached with the keyboard. */
  #makeScrollable(label: string | null): void {
    const scroller = this.#scroller;
    const scrolls = scroller.scrollHeight > scroller.clientHeight + 1 || scroller.scrollWidth > scroller.clientWidth + 1;
    if (scrolls) {
      scroller.tabIndex = 0;
      scroller.setAttribute('role', 'region');
      scroller.setAttribute('aria-label', `${label ?? 'Table'}, scrollable`);
    } else if (this.#root.activeElement !== scroller) {
      scroller.removeAttribute('tabindex');
      scroller.removeAttribute('role');
      scroller.removeAttribute('aria-label');
    }
  }

  #followScroll(): void {
    if (this.#body.windowed) this.#body.render();
  }

  #afterResize(): void {
    this.#followScroll();
    this.#makeScrollable(this.getAttribute('label'));
  }

  // Filters and nested tables

  #togglePanel(button: HTMLButtonElement, field: string): void {
    const wasOpen = this.#panel?.button === button;
    this.#closePanel(wasOpen);
    const column = this.#columns.find(candidate => candidate.field === field);
    if (wasOpen || !column) return;

    this.#panel = new FilterPanel(
      column,
      button,
      this.#query.filters[field],
      column.type === 'status' ? this.#optionsOf(column) : [],
      (filter, typed) => this.#setFilter(field, filter, typed),
      refocus => this.#closePanel(refocus),
    );
    button.setAttribute('aria-expanded', 'true');
    this.#root.append(this.#panel.node);
    this.#panel.open();
  }

  #closePanel(refocus: boolean): void {
    const panel = this.#panel;
    if (!panel) return;
    this.#panel = null;
    panel.button.setAttribute('aria-expanded', 'false');
    panel.destroy();
    if (refocus) panel.button.focus({ preventScroll: true });
  }

  /**
   * The choices of a status column. When the column does not name them they are the values in the
   * rows; from a data source only those of rows seen so far.
   */
  #optionsOf(column: Column): readonly StatusOption[] {
    if (column.options) return column.options;
    const filter = this.#query.filters[column.field];
    const values = new Set(filter?.type === 'status' ? filter.values : []);
    if (this.#source) this.#seen.get(column.field)?.forEach(value => values.add(value));
    else this.#addValues(values, column.field, this.#rows);
    return [...values].sort().map(value => ({ value }));
  }

  #addValues(values: Set<string>, field: string, rows: readonly object[]): void {
    for (const row of rows) {
      const value = toText(valueOf(row, field));
      if (value !== null) values.add(value);
    }
  }

  /** Remembers the values of status columns that do not name their choices. */
  #remember(rows: readonly object[]): void {
    for (const column of this.#columns) {
      if (column.type !== 'status' || column.options) continue;
      let values = this.#seen.get(column.field);
      if (!values) this.#seen.set(column.field, (values = new Set()));
      this.#addValues(values, column.field, rows);
    }
  }

  #setFilter(field: string, filter: Filter, typed: boolean): void {
    const filters = { ...this.#query.filters };
    if (isActive(filter)) filters[field] = filter;
    else delete filters[field];
    this.#change({ filters }, typed);
  }

  #sortNested(button: HTMLButtonElement): void {
    const table = button.closest('table')!;
    const context = nestedContexts.get(table);
    const field = button.closest('th')?.dataset['field'];
    if (!context || field === undefined) return;
    const { sort } = context.state;
    const next = nextSort(sort.get(context.path) ?? null, field);
    if (next) sort.set(context.path, next);
    else sort.delete(context.path);
    showSort(table.tHead!.rows[0]!, next);
    fillNested(table, context);
    this.#followScroll();
  }
}

/** Up to three of the widest values of a column, judged by their length. */
function widest(column: Column, rows: readonly object[]): unknown[] {
  if (column.type === 'status') {
    const options = (column.options ?? []).map(option => option.value);
    if (options.length > 0) {
      const length = (value: string) => (column.options!.find(option => option.value === value)?.label ?? value).length;
      return options.sort((a, b) => length(b) - length(a)).slice(0, 3);
    }
  }
  const best: { value: unknown; length: number }[] = [];
  for (const row of rows) {
    const value = valueOf(row, column.field);
    let length: number;
    if (column.type === 'number') {
      const number = toNumber(value);
      length = number === null ? 0 : formatNumber(number, column.decimals).length;
    } else if (column.type === 'date') {
      const date = toDate(value);
      length = date === null ? 0 : formatDate(date).length;
    } else {
      length = toText(value)?.length ?? 0;
    }
    if (best.length < 3 || length > best[2]!.length) {
      best.push({ value, length });
      best.sort((a, b) => b.length - a.length);
      best.length = Math.min(best.length, 3);
    }
  }
  return best.length > 0 ? best.map(entry => entry.value) : [null];
}
