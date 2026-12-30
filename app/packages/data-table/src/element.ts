// The <data-table> element: what the application sets, and drawing it.
import { Announcer } from './announcer.ts';
import { Body } from './body.ts';
import { h } from './dom.ts';
import { FilterPanel } from './filter-panel.ts';
import { headerRow, showSort } from './headers.ts';
import { RowStates } from './open-state.ts';
import { Pager } from './pager.ts';
import { cleanFilter, isActive, knownSort, RowIndex, rowsOf } from './query.ts';
import { RemoteRows } from './remote.ts';
import { colgroup, EXPANDER_WIDTH, width } from './rows.ts';
import { stateBlock, type State } from './states.ts';
import { stylesheet } from './styles.ts';
import { Toolbar } from './toolbar.ts';
import type { Column, Filter, Filters, LoadRows, NestedTable, PageSize, SortColumn, View } from './types.ts';
import { clickSort, normalizeView, pageInfo, sameValue } from './view.ts';

interface Drawn {
  /** The rows of the page. */
  rows: object[];
  /** How many rows match, if known. */
  total: number | undefined;
  state: State | undefined;
}

// On a server, where the module may be imported to render a page, there is no HTMLElement.
const Base = (globalThis.HTMLElement ?? class {}) as typeof HTMLElement;

const PROPERTIES = ['columns', 'nested', 'label', 'locale', 'theme', 'rows', 'loadRows', 'loading', 'error', 'search', 'filters', 'sort', 'pageSize', 'page'];

export class DataTableElement extends Base {
  static observedAttributes = ['locale', 'label'];

  #columns: Column[] = [];
  #rows: object[] | undefined;
  #nested: NestedTable | undefined;
  #shaped: string | undefined;
  #view: View = { search: '', filters: {}, sort: [], page: 1, pageSize: 25 };

  #index: RowIndex | undefined;
  #scheduled = false;
  #pagePinned = false;
  #loadRows: LoadRows | undefined;
  #remote: RemoteRows | undefined;
  #loading = false;
  #error = false;
  /** The change being drawn came from typing, so a server can wait for more of it. */
  #typed = false;
  /** Open rows and the sort orders of nested tables. */
  readonly #states = new RowStates();
  /** Set when the rows that show are no longer the ones the user had scrolled to. */
  #toTop = false;

  #toolbar!: Toolbar;
  #pager!: Pager;
  #panel!: FilterPanel;
  #scroller!: HTMLElement;
  #table!: HTMLTableElement;
  #colgroup!: HTMLElement;
  #thead!: HTMLTableSectionElement;
  #body!: Body;
  readonly #announcer = new Announcer();
  #headings: HTMLTableRowElement | undefined;
  #state: HTMLElement | undefined;

  constructor() {
    super();
    const root = this.attachShadow({ mode: 'open' });
    root.adoptedStyleSheets = [stylesheet()];
    this.#toolbar = new Toolbar({
      search: search => this.#change({ search }, true),
      remove: field => {
        if (this.#panel.field === field) this.#panel.close();
        this.#filter(field, undefined);
      },
      clear: () => {
        this.#panel.close();
        this.#change({ search: '', filters: {} });
      },
    });
    this.#pager = new Pager({
      page: page => this.#change({ page }),
      pageSize: pageSize => this.#change({ pageSize }),
    });
    this.#panel = new FilterPanel(root);
    this.#colgroup = h('colgroup');
    this.#thead = h('thead');
    const tbody = h('tbody');
    this.#table = h('table', {}, this.#colgroup, this.#thead, tbody);
    this.#scroller = h('div', { class: 'scroller', tabindex: 0, role: 'region', 'aria-label': 'Table rows' }, this.#table);
    this.#body = new Body(this.#table, tbody, this.#scroller);
    root.append(this.#toolbar.element, this.#scroller, this.#pager.element, this.#announcer.element);
  }

  connectedCallback(): void {
    // What an application set before this module ran is on the object itself: set it again.
    for (const name of PROPERTIES) {
      if (Object.prototype.hasOwnProperty.call(this, name)) {
        const self = this as unknown as Record<string, unknown>;
        const set = self[name];
        delete self[name];
        self[name] = set;
      }
    }
    this.#schedule();
  }

  disconnectedCallback(): void {
    this.#panel.close();
  }

  attributeChangedCallback(name: string): void {
    if (name !== 'label') return this.#reset();
    this.#table?.setAttribute('aria-label', this.label);
    // With several tables on a page, their scrolling areas need names of their own.
    this.#scroller?.setAttribute('aria-label', this.label ? `Table rows: ${this.label}` : 'Table rows');
  }

  get columns(): Column[] {
    return this.#columns;
  }
  set columns(columns: Column[]) {
    this.#columns = columns ?? [];
    this.#shape();
  }

  get nested(): NestedTable | undefined {
    return this.#nested;
  }
  set nested(nested: NestedTable | undefined) {
    this.#nested = nested ?? undefined;
    this.#shape();
  }

  get rows(): object[] | undefined {
    return this.#rows;
  }
  set rows(rows: object[] | undefined) {
    this.#rows = rows ?? undefined;
    this.#index = undefined;
    this.#schedule();
  }

  /** Rows from a server, one page at a time. While it is set, `rows` is not used. */
  get loadRows(): LoadRows | undefined {
    return this.#loadRows;
  }
  set loadRows(load: LoadRows | undefined) {
    if (load === this.#loadRows) return;
    this.#remote?.dispose();
    this.#loadRows = load ?? undefined;
    this.#remote = load ? new RemoteRows(load, () => this.#schedule()) : undefined;
    this.#schedule();
  }

  /** For an application that fetches `rows` itself: shows loading. */
  get loading(): boolean {
    return this.#loading;
  }
  set loading(loading: boolean) {
    this.#loading = !!loading;
    this.#schedule();
  }

  /** For an application that fetches `rows` itself: shows the error, with "Try again". */
  get error(): boolean {
    return this.#error;
  }
  set error(error: boolean) {
    this.#error = !!error;
    this.#schedule();
  }

  /** All that an application can read and set of what shows. */
  get view(): View {
    this.#flush();
    return structuredClone(this.#view);
  }

  /** Names the table for screen readers. */
  get label(): string {
    return this.getAttribute('label') ?? '';
  }
  set label(label: string) {
    this.setAttribute('label', label ?? '');
  }

  /** Formats numbers and dates, for example `da-DK`. Without it: `5,000.00` and `13 Mar 2026`. */
  get locale(): string | undefined {
    return this.getAttribute('locale') ?? undefined;
  }
  set locale(locale: string | undefined) {
    if (locale) this.setAttribute('locale', locale);
    else this.removeAttribute('locale');
  }

  /** `light` or `dark`. Without it the table follows the operating system. */
  get theme(): 'light' | 'dark' | undefined {
    const theme = this.getAttribute('theme');
    return theme === 'light' || theme === 'dark' ? theme : undefined;
  }
  set theme(theme: 'light' | 'dark' | undefined) {
    if (theme) this.setAttribute('theme', theme);
    else this.removeAttribute('theme');
  }

  get search(): string {
    return this.#view.search;
  }
  set search(search: string) {
    this.#set({ search });
  }

  get filters(): Filters {
    return structuredClone(this.#view.filters);
  }
  set filters(filters: Filters) {
    const open = this.#panel?.field;
    if (this.#set({ filters }) && open !== undefined) this.#panel.show(this.#view.filters[open]);
  }

  get sort(): SortColumn[] {
    return structuredClone(this.#view.sort);
  }
  set sort(sort: SortColumn[]) {
    this.#set({ sort });
  }

  get page(): number {
    this.#flush();
    return this.#view.page;
  }
  set page(page: number) {
    // A page set together with a new search, filter, sort order or page size is the page to show.
    // "Together" is in one turn: a page that changes nothing is forgotten right after it.
    if (!this.#pagePinned) {
      this.#pagePinned = true;
      queueMicrotask(() => (this.#pagePinned = false));
    }
    this.#set({ page });
  }

  get pageSize(): PageSize {
    return this.#view.pageSize;
  }
  set pageSize(pageSize: PageSize) {
    this.#set({ pageSize });
  }

  /** A change of the view, by the application or by the user. Returns whether it changed anything. */
  #set(change: Partial<View>): boolean {
    const wanted = normalizeView(change);
    const changed = (Object.keys(wanted) as (keyof View)[]).filter(name => !sameValue(wanted[name], this.#view[name]));
    if (!changed.length) return false;
    // A new search, filter, sort order or page size starts at the first page.
    if (changed.some(name => name !== 'page') && !('page' in wanted) && !this.#pagePinned) wanted.page = 1;
    this.#view = { ...this.#view, ...wanted };
    this.#toTop = true;
    this.#schedule();
    return true;
  }

  /** A change by the user: the application is told. */
  #change(change: Partial<View>, typed = false): void {
    this.#pagePinned = false;
    if (!this.#set(change)) return;
    this.#typed = typed;
    this.#flush();
    this.dispatchEvent(new CustomEvent<View>('view-change', { detail: this.view, bubbles: true }));
  }

  #filter(field: string, filter: Filter | undefined, typed = false): void {
    const filters = { ...this.#view.filters };
    if (filter) filters[field] = filter;
    else delete filters[field];
    this.#change({ filters }, typed);
  }

  #openFilter(field: string, button: HTMLButtonElement): void {
    const column = this.#columns.find(c => c.field === field)!;
    this.#panel.toggle(column, button, this.#view.filters[field], (filter, typed) => this.#filter(field, filter, typed));
  }

  /**
   * The columns or the nested tables were set. An application may well build the same ones anew
   * each time it renders, so only a real change draws the table again.
   */
  #shape(): void {
    const shape = JSON.stringify([this.#columns, this.#nested]);
    if (shape === this.#shaped) return;
    this.#shaped = shape;
    this.#index = undefined;
    this.#reset();
  }

  /** Draws the header and every row anew. */
  #reset(): void {
    if (!this.#thead) return;
    this.#panel.close();
    const expander = !!this.#nested;
    this.#colgroup.replaceChildren(...colgroup(this.#columns, expander, true).children);
    this.#table.style.minWidth = `${this.#columns.reduce((sum, c) => sum + width(c), expander ? EXPANDER_WIDTH : 0)}px`;
    this.#headings = headerRow(this.#columns, 0, expander, {
      sort: (field, add) => this.#change({ sort: clickSort(knownSort(this.#view.sort, this.#columns), field, add) }),
      filter: (field, button) => this.#openFilter(field, button),
    });
    this.#thead.replaceChildren(this.#headings);
    this.#schedule();
  }

  #schedule(): void {
    if (this.#scheduled) return;
    this.#scheduled = true;
    queueMicrotask(() => this.#flush());
  }

  #flush(): void {
    if (!this.#scheduled) return;
    this.#scheduled = false;
    this.#render();
  }

  #render(): void {
    const view = this.#view;
    const filtered = this.#toolbar.update(view, this.#columns, this.locale);
    if (this.#headings) {
      showSort(this.#headings, this.#columns, view.sort);
      for (const th of this.#headings.querySelectorAll<HTMLElement>(':scope > th')) {
        th.querySelector('.filter')?.classList.toggle('active', filtered.has(th.dataset.field!));
      }
    }
    const { rows, total, state } = this.#remote ? this.#fromServer() : this.#fromRows();
    if (this.#toTop) this.#scroller.scrollTop = 0;
    this.#toTop = false;
    const level = { columns: this.#columns, nested: this.#nested, level: 0, states: this.#states };
    const offset = rows.length ? pageInfo(total!, view.page, view.pageSize).start : 0;
    this.#body.draw(rows, offset, total ?? 0, level, this.locale);
    this.#show(state);
    const chosen = JSON.stringify([view.search, view.filters]);
    this.#announcer.update(state, total, chosen, !!view.search || !!filtered.size, this.locale);
    this.#scroller.setAttribute('aria-busy', String(state === 'loading'));
    this.#pager.update(total, view.page, view.pageSize, this.locale);
  }

  /** What the server is asked for: the view without filters and sort orders that say nothing. */
  #query(): View {
    const view = this.#view;
    const active = this.#columns.filter(c => isActive(view.filters[c.field], c));
    const filters = Object.fromEntries(active.map(c => [c.field, cleanFilter(view.filters[c.field]!, c)]));
    return { search: view.search, filters, sort: knownSort(view.sort, this.#columns), page: view.page, pageSize: view.pageSize };
  }

  #fromServer(): Drawn {
    const remote = this.#remote!;
    const view = this.#view;
    // Without columns there is no telling which filters and sort orders count.
    if (!this.#columns.length) return { rows: [], total: undefined, state: 'loading' };
    const query = this.#query();
    const total = remote.totalFor(query);
    if (total !== undefined) query.page = view.page = pageInfo(total, view.page, view.pageSize).page;
    remote.request(query, this.#typed);
    this.#typed = false;
    const state = this.#loading ? 'loading' : this.#error ? 'error' : remote.status !== 'ready' ? remote.status : total ? undefined : 'empty';
    return { rows: state ? [] : remote.rows!, total, state };
  }

  #fromRows(): Drawn {
    const view = this.#view;
    this.#index ??= new RowIndex(rowsOf(this.#rows), this.#columns, this.#nested);
    const state = this.#loading ? 'loading' : this.#error ? 'error' : undefined;
    // While loading or after an error, rows that are not there yet say nothing about the total.
    if (!this.#rows || (state && !this.#rows.length)) return { rows: [], total: undefined, state };
    const result = this.#index.query(view);
    if (state) return { rows: [], total: result.length, state };
    const info = pageInfo(result.length, view.page, view.pageSize);
    view.page = info.page;
    return { rows: result.slice(info.start, info.end), total: result.length, state: result.length ? undefined : 'empty' };
  }

  #retry(): void {
    this.#scroller.focus({ preventScroll: true });
    if (this.#remote?.status === 'error') this.#remote.retry();
    else this.dispatchEvent(new CustomEvent('retry', { bubbles: true }));
  }

  #show(state: State | undefined): void {
    if (this.#state?.dataset.testid === (state && `table-${state}`)) return;
    this.#state?.remove();
    this.#state = state && stateBlock(state, () => this.#retry());
    if (this.#state) this.#scroller.append(this.#state);
  }
}
