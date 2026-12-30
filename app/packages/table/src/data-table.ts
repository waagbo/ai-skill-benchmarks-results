import { chipText } from './model/chips.js';
import { createLocalSource } from './model/local-source.js';
import { paginate } from './model/page.js';
import { createRemoteSource } from './model/remote-source.js';
import { nextSort } from './model/sort.js';
import { defaultQuery, effectiveQuery, mergeQuery, parsePageSize, sameQuery } from './model/query.js';
import type { Column, DataSource, NestedTable, PageSize, Row, TableQuery, Theme } from './types.js';
import { createBody, type RowSource } from './view/body.js';
import { colgroup, viewColumns, type ViewColumn } from './view/columns.js';
import { el, setAttributes } from './view/dom.js';
import { createFilterPanel } from './view/filter-panel.js';
import { createHeader, type Header } from './view/header.js';
import { createPager } from './view/pager.js';
import { createNesting, createNestingState } from './view/nesting.js';
import { createRow } from './view/row.js';
import { createStates, type State } from './view/states.js';
import { createToolbar } from './view/toolbar.js';
import { styleSheet } from './view/styles.js';

// Importing must work without a DOM (server rendering), where HTMLElement does not exist.
// eslint-disable-next-line @typescript-eslint/no-extraneous-class -- an empty stand-in, never constructed
const Base = typeof HTMLElement === 'undefined' ? (class {} as typeof HTMLElement) : HTMLElement;

/** The attribute of each property that has one. */
const ATTRIBUTES: Readonly<Record<string, string>> = {
  theme: 'theme',
  rowKey: 'row-key',
  locale: 'locale',
  label: 'label',
  pageSize: 'page-size',
};

export class DataTableElement extends Base {
  static readonly observedAttributes = ['page-size', 'row-key', 'locale', 'label', 'theme'];

  /** As set; entries that don't fit the columns are left out when it is used and read. */
  #query: TableQuery = defaultQuery();
  #columns: readonly Column[] = [];
  /** Undefined until the application gives rows: the table is loading. */
  #rows: readonly Row[] | undefined;
  #nested: NestedTable | undefined;
  #rowKey = 'id';
  #locale: string | undefined;
  #theme: Theme = 'auto';
  #label: string | undefined;
  /** Columns with their formats and widths; made again when what they come from changes. */
  #view: ViewColumn[] | undefined;
  #header: Header | undefined;
  #local: ReturnType<typeof createLocalSource> | undefined;
  #dataSource: DataSource | undefined;
  #remote: ReturnType<typeof createRemoteSource> | undefined;
  #loading = false;
  #error = false;
  /** Whether the column widths have seen some rows. */
  #sized = false;
  #wrapper!: HTMLDivElement; // assigned in the constructor by #build
  #table!: HTMLTableElement; // assigned in the constructor by #build
  #colgroup!: HTMLTableColElement; // assigned in the constructor by #build
  #head!: HTMLTableSectionElement; // assigned in the constructor by #build
  #body!: HTMLTableSectionElement; // assigned in the constructor by #build
  #viewport!: HTMLDivElement; // assigned in the constructor by #build
  #pager!: ReturnType<typeof createPager>; // assigned in the constructor by #build
  #rowsInView!: ReturnType<typeof createBody>; // assigned in the constructor by #build
  #source: RowSource | undefined;
  /** Which rows are open and how nested tables are sorted. */
  readonly #nesting = createNestingState();
  #toolbar!: ReturnType<typeof createToolbar>; // assigned in the constructor by #build
  #states!: ReturnType<typeof createStates>; // assigned in the constructor by #build
  #filters!: ReturnType<typeof createFilterPanel>; // assigned in the constructor by #build
  /** What the rows in view answer to; a change scrolls back to the top. */
  #shown = '';
  #renderPending = false;
  /** Attributes to pass over once: a script set their property before the element was defined. */
  readonly #scripted = new Set<string>();

  constructor() {
    super();
    this.#build();
    this.#upgrade([
      'loading',
      'error',
      'dataSource',
      'theme',
      'nested',
      'rowKey',
      'locale',
      'label',
      'columns',
      'rows',
      'pageSize',
      'query',
    ]);
  }

  attributeChangedCallback(name: string, old: string | null, value: string | null): void {
    // The markup is read after the element is made, and must not undo what a script set before that.
    if (old === null && this.#scripted.delete(name)) return;
    if (name === 'page-size') this.pageSize = parsePageSize(value) ?? 25;
    if (name === 'row-key') this.rowKey = value ?? 'id';
    if (name === 'locale') this.locale = value ?? undefined;
    if (name === 'label') this.label = value ?? undefined;
    if (name === 'theme') this.theme = value as Theme;
  }

  /** 'auto' follows the operating system. */
  get theme(): Theme {
    return this.#theme;
  }

  set theme(value: Theme) {
    this.#theme = value === 'light' || value === 'dark' ? value : 'auto';
    this.#wrapper.style.colorScheme = this.#theme === 'auto' ? '' : this.#theme;
  }

  /** The property that identifies a row. */
  get rowKey(): string {
    return this.#rowKey;
  }

  set rowKey(value: string) {
    this.#rowKey = value || 'id';
    this.#source = undefined;
    this.#scheduleRender();
  }

  /** Number and date formats. Sorting does not follow it. */
  get locale(): string | undefined {
    return this.#locale;
  }

  set locale(value: string | undefined) {
    this.#locale = value || undefined;
    this.#reset();
    this.#scheduleRender();
  }

  /** The accessible name of the table. */
  get label(): string | undefined {
    return this.#label;
  }

  set label(value: string | undefined) {
    this.#label = value ?? undefined;
    this.#scheduleRender();
  }

  get query(): TableQuery {
    return structuredClone(effectiveQuery(this.#query, this.#columns));
  }

  /** Any part of the query; the rest stays. */
  set query(value: Partial<TableQuery>) {
    const next = mergeQuery(this.#query, value ?? {});
    // Only a different value replaces what is being typed: applications often hand the query back.
    if (next.search !== this.#query.search) this.#toolbar.cancelTyping();
    if (JSON.stringify(next.filters) !== JSON.stringify(this.#query.filters)) this.#filters.cancelTyping();
    if (sameQuery(next, this.#query)) return;
    this.#query = next;
    this.#scheduleRender();
  }

  get pageSize(): PageSize {
    return this.#query.pageSize;
  }

  set pageSize(value: PageSize) {
    this.query = { pageSize: value };
  }

  get columns(): readonly Column[] {
    return this.#columns;
  }

  set columns(value: readonly Column[]) {
    this.#columns = value ?? [];
    this.#reset();
    this.#scheduleRender();
  }

  get rows(): readonly Row[] {
    return this.#rows ?? [];
  }

  set rows(value: readonly Row[]) {
    this.#rows = value ?? undefined;
    // The headings stay, and with them an open filter and its focus.
    this.#resetRows();
    this.#scheduleRender();
  }

  /** Gets one page at a time, as from a server. When set, `rows` is ignored. */
  get dataSource(): DataSource | undefined {
    return this.#dataSource;
  }

  set dataSource(value: DataSource | undefined) {
    if ((value ?? undefined) === this.#dataSource) return;
    this.#remote?.dispose();
    this.#dataSource = value ?? undefined;
    this.#remote = value ? createRemoteSource(value, () => this.#scheduleRender()) : undefined;
    this.#reset();
    this.#scheduleRender();
  }

  /** Shows the loading state while the application fetches rows itself. */
  get loading(): boolean {
    return this.#loading;
  }

  set loading(value: boolean) {
    this.#loading = Boolean(value);
    this.#scheduleRender();
  }

  /** Shows the error state after the application failed to fetch rows. */
  get error(): boolean {
    return this.#error;
  }

  set error(value: boolean) {
    this.#error = Boolean(value);
    this.#scheduleRender();
  }

  /** Asks the data source for the current page again. */
  reload(): void {
    this.#remote?.reload();
    this.#scheduleRender();
  }

  get nested(): NestedTable | undefined {
    return this.#nested;
  }

  set nested(value: NestedTable | undefined) {
    this.#nested = value;
    this.#reset();
    this.#scheduleRender();
  }

  #build(): void {
    const root = this.attachShadow({ mode: 'open' });
    root.adoptedStyleSheets = [styleSheet()];
    this.#colgroup = el('colgroup');
    this.#head = el('thead');
    this.#body = el('tbody');
    this.#table = el('table', { part: 'table' }, this.#colgroup, this.#head, this.#body);
    this.#viewport = el('div', { class: 'viewport', part: 'viewport' }, this.#table);
    this.#viewport.addEventListener('pointerover', showCutText);
    this.#rowsInView = createBody(this.#viewport, this.#table, this.#body);
    this.#pager = createPager({
      page: (page) => this.#change({ page }),
      pageSize: (pageSize) => this.#change({ pageSize }),
    });
    // Holds the colour scheme for the table and for the filter panel.
    this.#wrapper = el('div', { class: 'wrapper' });
    root.append(this.#wrapper);
    this.#toolbar = createToolbar({
      search: (search) => this.#change({ search }),
      typingDelay: () => this.#typingDelay(),
      remove: (field) => this.#removeFilter(field),
      clear: () => this.#change({ search: '', filters: [] }),
    });
    this.#filters = createFilterPanel(this.#wrapper, {
      filter: (field) => this.#query.filters.find((filter) => filter.field === field),
      change: (field, filter) => {
        const others = effectiveQuery(this.#query, this.#columns).filters.filter(
          (each) => each.field !== field,
        );
        this.#change({ filters: [...others, filter] });
      },
      typingDelay: () => this.#typingDelay(),
    });
    root.addEventListener('keydown', (event) => this.#filters.keydown(event as KeyboardEvent));
    this.#states = createStates(() => this.#retry());
    this.#viewport.append(this.#states.element);
    this.#wrapper.append(
      el(
        'div',
        { class: 'frame', part: 'frame' },
        this.#toolbar.element,
        this.#viewport,
        this.#pager.element,
        this.#states.live,
      ),
    );
  }

  disconnectedCallback(): void {
    this.#filters.close();
  }

  #removeFilter(field: string): void {
    const { filters } = effectiveQuery(this.#query, this.#columns);
    this.#change({ filters: filters.filter((filter) => filter.field !== field) });
  }

  #chips(query: TableQuery, view: readonly ViewColumn[]) {
    return query.filters.flatMap((filter) => {
      const found = view.find(({ column }) => column.field === filter.field);
      return found ? [{ field: filter.field, text: chipText(filter, found.column, found.format) }] : [];
    });
  }

  /** Typing takes effect within 100 ms in the browser; a server is asked a little later. */
  #typingDelay(): number {
    return this.#dataSource ? 250 : 60;
  }

  #retry(): void {
    // The button is about to go; the keyboard stays in the table.
    this.shadowRoot?.querySelector<HTMLInputElement>('.search')?.focus();
    this.dispatchEvent(new CustomEvent('data-table-retry', { bubbles: true, composed: true }));
    this.reload();
  }

  /** Properties assigned before the element was defined sit on the instance and hide the accessors. */
  #upgrade(names: (keyof this & string)[]): void {
    for (const name of names) {
      if (!Object.hasOwn(this, name)) continue;
      const value = this[name];
      // eslint-disable-next-line @typescript-eslint/no-dynamic-delete -- removes the shadowing property
      delete this[name];
      this[name] = value;
      const attribute =
        name === 'query' && (value as Partial<TableQuery>)?.pageSize ? 'page-size' : ATTRIBUTES[name];
      // Without the attribute in the markup there is nothing to pass over.
      if (attribute && this.hasAttribute(attribute)) this.#scripted.add(attribute);
    }
  }

  /** Forgets what was made from the columns, rows and locale. */
  #reset(): void {
    this.#filters.close();
    this.#view = undefined;
    this.#header = undefined;
    this.#resetRows();
  }

  /** Forgets what was made from the rows. */
  #resetRows(): void {
    this.#sized = false;
    this.#local = undefined;
    this.#source = undefined;
  }

  /** A change made by the user, which the application is told about. */
  #change(part: Partial<TableQuery>): void {
    const next = mergeQuery(effectiveQuery(this.#query, this.#columns), part);
    if (sameQuery(next, this.#query)) return;
    this.#query = next;
    this.dispatchEvent(
      new CustomEvent('data-table-query-change', { detail: this.query, bubbles: true, composed: true }),
    );
    this.#scheduleRender();
  }

  #scheduleRender(): void {
    if (this.#renderPending) return;
    this.#renderPending = true;
    queueMicrotask(() => {
      this.#renderPending = false;
      this.#render();
    });
  }

  #render(): void {
    const query = effectiveQuery(this.#query, this.#columns);
    const sample = this.#remote ? [] : this.rows;
    const view = (this.#view ??= viewColumns(this.#columns, sample, this.#locale));
    if (!this.#header) {
      this.#header = createHeader(view, 0, this.#nested !== undefined, {
        sort: (field, adding) =>
          this.#change({ sort: nextSort(effectiveQuery(this.#query, this.#columns).sort, field, adding) }),
        filter: (column, button) => this.#filters.toggle(column, button),
      });
      this.#colgroup.replaceChildren(...colgroup(view, this.#nested !== undefined));
      this.#head.replaceChildren(this.#header.row);
      this.#sized = sample.length > 0;
    }
    this.#header.update(query.sort, new Set(query.filters.map((filter) => filter.field)));
    this.#filters.update();
    this.#toolbar.update({ search: query.search, filters: this.#chips(query, view) });
    setAttributes(this.#table, { 'aria-label': this.#label });

    const { status, rows, total } = this.#result(query);
    if (!this.#sized && rows.length > 0) {
      // From the rows in their original order where all are here, or else from the first page.
      const sized = viewColumns(this.#columns, sample.length > 0 ? sample : rows, this.#locale);
      this.#colgroup.replaceChildren(...colgroup(sized, this.#nested !== undefined));
      this.#sized = true;
    }
    this.#showRows(rows, query, view);
    const state: State | undefined = status !== 'ready' ? status : total === 0 ? 'empty' : undefined;
    this.#states.update(state, total ?? 0);
    this.#pager.update({
      total,
      page: paginate(total ?? 0, query.page, query.pageSize),
      pageSize: query.pageSize,
      locale: this.#locale,
    });
    // A page past the end moves to the last one.
    if (total !== undefined && status === 'ready') {
      const { page } = paginate(total, query.page, query.pageSize);
      if (page !== query.page) this.#change({ page });
    }
  }

  /** The rows to show and how they are doing, from the data source or from `rows`. */
  #result(query: TableQuery): {
    status: 'loading' | 'ready' | 'error';
    rows: readonly Row[];
    total: number | undefined;
  } {
    let result;
    if (this.#remote) {
      if (this.#columns.length > 0) this.#remote.load(query);
      result = this.#remote.state();
    } else if (this.#rows) {
      this.#local ??= createLocalSource(this.#rows, this.#columns, this.#nested);
      result = { status: 'ready' as const, ...this.#local(query) };
    } else {
      result = { status: 'loading' as const, rows: [], total: undefined };
    }
    const { status, rows, total } = result;
    if (this.#error) return { status: 'error', rows: [], total };
    if (this.#loading) return { status: 'loading', rows: [], total };
    return { status, rows, total };
  }

  #rowSource(view: ViewColumn[]): RowSource {
    const rowKey = this.#rowKey;
    const nesting =
      this.#nested &&
      createNesting(this.#nested, {
        state: this.#nesting,
        rowKey,
        locale: this.#locale,
        changed: () => this.#rowsInView.refresh(),
      });
    const columnCount = view.length + (nesting ? 1 : 0);
    return {
      columnCount,
      create: (row) => {
        const tr = createRow(row, view, 0, rowKey);
        return nesting ? nesting.decorate(tr, row) : tr;
      },
      openHeight: (row) => nesting?.openHeight(row) ?? 0,
      detail: (row) => nesting?.detail(row, columnCount),
    };
  }

  #showRows(rows: readonly Row[], query: TableQuery, view: ViewColumn[]): void {
    this.#source ??= this.#rowSource(view);
    const shown = JSON.stringify(query);
    if (shown !== this.#shown) this.#viewport.scrollTop = 0;
    this.#shown = shown;
    this.#rowsInView.show(rows, this.#source);
  }
}

/** A cell or heading whose text is cut gets the whole text as a tooltip. */
function showCutText(event: Event): void {
  const cell = (event.target as Element).closest('td, th');
  if (!(cell instanceof HTMLTableCellElement)) return;
  if (cell.scrollWidth > cell.clientWidth) cell.title = cell.textContent ?? '';
  else cell.removeAttribute('title');
}
