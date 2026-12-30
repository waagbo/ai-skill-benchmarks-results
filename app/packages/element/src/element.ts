import { createActiveFilters } from './active-filters.ts';
import { createColumnWidths, holdWidths } from './column-widths.ts';
import { filterKind, type Condition } from './filter-kinds.ts';
import { createFilterPanel, filterButton, showFilters } from './filter-panel.ts';
import { formatValue } from './format.ts';
import { createNestedRows, openerHeading } from './nested-rows.ts';
import { createPager } from './pager.ts';
import { firstNumber, type LoadRows, type Query } from './query.ts';
import { describeSortOrder, headingCell, nextSortOrder, showSortOrder } from './sort-header.ts';
import { createBrowserSource, createServerSource, type Source } from './sources.ts';
import { dotColours, styleSheet } from './styles.ts';
import type { Column, NestedTable, Row, Theme } from './types.ts';
import { choiceOf, isEmpty, valueOf } from './values.ts';
import { createVisibleRows } from './visible-rows.ts';

// Outside a browser there is no HTMLElement to extend, and importing must not fail.
const Base = (globalThis.HTMLElement ?? class {}) as typeof HTMLElement;

const COUNT: Column = { field: '', header: '', type: 'number' };

/** How long a Server source is left alone after a key press, in milliseconds, as more typing may follow. */
const TYPING_PAUSE = 250;

export class DataTableElement extends Base {
  /** `theme` needs no watching: the style sheet reads it. */
  static readonly observedAttributes = ['locale'];

  #columns: readonly Column[] = [];
  // The columns as they were written when last drawn.
  #columnsDrawn = '[]';
  #rowId = 'id';
  #nested: NestedTable | undefined;
  readonly #browser = createBrowserSource({
    query: () => this.#query,
    move: (query) => (this.#query = query),
    draw: () => this.#drawRows(),
    columns: () => this.#columns,
    nested: () => this.#nested,
    retry: () => this.dispatchEvent(new Event('retry')),
  });
  readonly #server = createServerSource({
    query: () => this.#query,
    move: (query) => (this.#query = query),
    draw: () => this.#drawRows(),
  });
  // The one in use: the Server source once the application gives a function to load rows with.
  #source: Source = this.#browser;
  // The user's choices.
  #query: Query = { search: '', filters: [], sort: [], page: 1, pageSize: 25 };
  readonly #scroll: HTMLElement;
  readonly #pager: ReturnType<typeof createPager>;
  readonly #table: HTMLTableElement;
  readonly #head: HTMLTableRowElement;
  readonly #columnWidths: ReturnType<typeof createColumnWidths>;
  readonly #visibleRows: ReturnType<typeof createVisibleRows>;
  readonly #nestedRows: ReturnType<typeof createNestedRows>;
  readonly #filterPanel: ReturnType<typeof createFilterPanel>;
  readonly #activeFilters: ReturnType<typeof createActiveFilters>;
  readonly #status: HTMLElement;
  // Shift was held for the Enter or Space that is clicking a button: Firefox leaves it out of that click.
  #shiftKey = false;
  // Says what a Sort order has become.
  readonly #sortNote = document.createElement('div');

  constructor() {
    super();
    const root = this.attachShadow({ mode: 'open' });
    root.adoptedStyleSheets = [styleSheet()];
    root.innerHTML =
      '<div class="frame"><div class="toolbar">' +
      '<input type="search" data-testid="search" aria-label="Search" placeholder="Search"></div>' +
      '<div class="scroll" tabindex="0" role="region" aria-label="Rows">' +
      '<table><thead><tr aria-rowindex="1"></tr></thead></table><div role="status"></div></div></div>';
    this.#table = root.querySelector('table')!;
    this.#head = root.querySelector('thead tr')!;
    this.#status = root.querySelector('[role=status]')!;
    this.#scroll = root.querySelector('.scroll')!;
    this.#columnWidths = createColumnWidths(this.#table, (row, column) => this.#cell(row, column));
    this.#nestedRows = createNestedRows({
      table: this.#table,
      rowId: () => this.#rowId,
      locale: () => this.locale,
      cell: (row, column) => this.#cell(row, column),
      count: (count) => formatValue(count, COUNT, this.locale),
      announce: (text) => (this.#sortNote.textContent = text),
    });
    this.#visibleRows = createVisibleRows(this.#scroll, this.#table);
    this.#pager = createPager((query) => this.#choose(query));
    this.#sortNote.className = 'announcement';
    this.#sortNote.ariaLive = 'polite';
    root.querySelector('.frame')!.append(this.#sortNote, this.#pager.element);
    const search = root.querySelector('input')!;
    this.#filterPanel = createFilterPanel({
      root,
      headings: this.#head,
      scroll: this.#scroll,
      columns: () => this.#columns,
      filters: () => this.#query.filters,
      change: (field, condition, typed) => this.#setFilter(field, condition, typed ? TYPING_PAUSE : 0),
    });
    this.#activeFilters = createActiveFilters(search, {
      remove: (field) => this.#setFilter(field, undefined),
      clear: () => {
        search.value = '';
        this.#choose({ ...this.#query, search: '', filters: [], page: 1 });
      },
    });
    search.addEventListener('input', () => {
      // Spaces at the ends make no difference to the matches, so typing one is no new search.
      const text = search.value.trim();
      if (text !== this.#query.search) this.#choose({ ...this.#query, search: text, page: 1 }, TYPING_PAUSE);
    });
    this.#table.addEventListener('keydown', (event) => {
      // Only on a button does the key click: a space may also be typed in a filter, which lies in a heading.
      const clicks = (event.key === 'Enter' || event.key === ' ') && (event.target as Element).matches('button');
      this.#shiftKey = clicks && event.shiftKey;
    });
    this.#table.addEventListener('click', (event) => {
      // A click of the pointer has a count, and says for itself whether Shift was held.
      const add = event.shiftKey || (event.detail === 0 && this.#shiftKey);
      this.#shiftKey = false;
      const button = (event.target as Element).closest('button');
      if (!button) return;
      // The main table's sort buttons are in its headings. What is in its rows is for them to handle.
      if (!this.#head.contains(button)) this.#nestedRows.click(button, add);
      else if (button.dataset.testid === 'sort-button') this.#sortBy(button.closest('th')!.dataset.field!, add);
      else if (button.dataset.testid === 'filter-button') this.#filterPanel.toggle(button.closest('th')!.dataset.field!);
    });
    this.#status.addEventListener('click', (event) => {
      if ((event.target as Element).closest('[data-testid=table-retry]')) this.#source.retry();
    });
    this.#drawRows();

    // Properties set before the element was defined hide the accessors. Set them again through the accessors.
    for (const name of ['theme', 'locale', 'rowId', 'columns', 'nested', 'rows', 'error', 'loadRows'] as const) {
      if (Object.hasOwn(this, name)) {
        const value = this[name];
        delete (this as Partial<DataTableElement>)[name];
        Object.assign(this, { [name]: value });
      }
    }
  }

  attributeChangedCallback(_name: string, before: string | null, after: string | null): void {
    if (before !== after) this.#drawRows();
  }

  disconnectedCallback(): void {
    // An open panel listens to the whole page.
    this.#filterPanel.close();
  }

  /** `light` or `dark`. Without it, the table follows the operating system. */
  get theme(): Theme | undefined {
    const theme = this.getAttribute('theme');
    return theme === 'light' || theme === 'dark' ? theme : undefined;
  }

  set theme(theme: Theme | undefined) {
    this.#setOrRemove('theme', theme);
  }

  /** The Format language, as a tag such as `nb-NO`. Without it, numbers and dates are written as in British English. */
  get locale(): string | undefined {
    return this.getAttribute('locale') || undefined;
  }

  set locale(locale: string | undefined) {
    this.#setOrRemove('locale', locale);
  }

  #setOrRemove(attribute: string, value: string | undefined): void {
    if (value) this.setAttribute(attribute, value);
    else this.removeAttribute(attribute);
  }

  get columns(): readonly Column[] {
    return this.#columns;
  }

  set columns(columns: readonly Column[]) {
    this.#columns = columns;
    // An application may write this anew at any time, as React does with columns written inline. Only a change is worth
    // drawing: drawing the headings anew moves an open filter, and a half-typed date starts over.
    const written = JSON.stringify(columns);
    if (written === this.#columnsDrawn) return;
    this.#columnsDrawn = written;
    this.#drawHead();
    // A column that is gone is no longer sorted or filtered by, nor one whose filter is now of another kind.
    const column = (field: string) => columns.find((column) => column.field === field);
    const sort = this.#query.sort.filter(({ field }) => column(field));
    const filters = this.#query.filters.filter((filter) => {
      const of = column(filter.field);
      return of && filterKind(of)?.fits(filter);
    });
    if (sort.length === this.#query.sort.length && filters.length === this.#query.filters.length) this.#drawRows();
    else this.#choose({ ...this.#query, sort, filters, page: 1 });
  }

  /** The Nested tables: which field of a row holds the rows under it, and their columns. */
  get nested(): NestedTable | undefined {
    return this.#nested;
  }

  set nested(nested: NestedTable | undefined) {
    // An application may write this anew at any time. Only a change is worth drawing.
    if (JSON.stringify(nested) === JSON.stringify(this.#nested)) return;
    this.#nested = nested ?? undefined;
    this.#drawHead();
    this.#drawRows();
  }

  /** The Browser source: all rows. Never set means loading; an empty list means nothing found. */
  get rows(): readonly Row[] | undefined {
    return this.#browser.rows;
  }

  set rows(rows: readonly Row[] | undefined) {
    this.#browser.rows = rows ?? undefined;
    if (this.#source === this.#browser) this.#drawRows();
  }

  /** For a Browser source: the application could not fetch the rows. "Try again" raises `retry`. */
  get error(): boolean {
    return this.#browser.error;
  }

  set error(error: boolean) {
    this.#browser.error = Boolean(error);
    this.#drawRows();
  }

  /**
   * The Server source. When it is set, `rows` is ignored.
   * Another function is used from the next request on; call `reload()` to fetch with it at once.
   */
  get loadRows(): LoadRows | undefined {
    return this.#server.loadRows;
  }

  set loadRows(loadRows: LoadRows | undefined) {
    this.#server.loadRows = loadRows ?? undefined;
    const source = loadRows ? this.#server : this.#browser;
    if (source === this.#source) return;
    this.#source.stop();
    this.#server.forget();
    this.#source = source;
    source.refresh();
  }

  /** Fetches or computes the rows again, with the user's current choices. */
  reload(): void {
    this.#source.forget();
    this.#columnWidths.refit();
    this.#source.refresh();
  }

  /** The field that identifies a row. */
  get rowId(): string {
    return this.#rowId;
  }

  set rowId(field: string) {
    this.#rowId = field;
    this.#drawRows();
  }

  #drawHead(): void {
    // An application may write its columns anew at any time: an open filter stays open, and focus stays on the same
    // column's button.
    const active = this.shadowRoot!.activeElement as HTMLElement | null;
    const focused =
      active?.matches('button') && this.#head.contains(active)
        ? { field: active.closest('th')!.dataset.field, testid: active.dataset.testid }
        : undefined;
    const reopen = this.#filterPanel.keepOpen();
    // The heading with an open filter stays where it is when it can: taken out and put back, a half-typed date in the
    // filter would start over.
    const kept = this.#filterPanel.unchangedHeading();
    const headings = this.#columns.map((column) => {
      if (column.field === kept?.dataset.field) return kept;
      const heading = headingCell(column, 0);
      const button = filterButton(column);
      if (button) {
        heading.append(button);
        // Named after the column alone, not after its buttons too.
        heading.setAttribute('aria-label', column.header);
      }
      return heading;
    });
    if (this.#nested) headings.unshift(openerHeading());
    const at = kept ? headings.indexOf(kept) : -1;
    if (at < 0) this.#head.replaceChildren(...headings);
    else {
      for (const cell of [...this.#head.cells]) if (cell !== kept) cell.remove();
      kept!.before(...headings.slice(0, at));
      kept!.after(...headings.slice(at + 1));
    }
    for (const heading of this.#head.cells) {
      if (focused && heading.dataset.field === focused.field) {
        heading.querySelector<HTMLElement>(`[data-testid=${focused.testid}]`)?.focus();
      }
    }
    reopen();
  }

  /** The user's new condition for a column, or none. */
  #setFilter(field: string, condition: Condition | undefined, pause?: number): void {
    // In the order of the columns.
    const filters = this.#columns.flatMap((column) => {
      if (column.field !== field) return this.#query.filters.filter((filter) => filter.field === column.field);
      return condition ? [{ field, ...condition }] : [];
    });
    // Such as a space typed at an end, which makes no difference to the matches.
    if (JSON.stringify(filters) === JSON.stringify(this.#query.filters)) return;
    this.#choose({ ...this.#query, filters, page: 1 }, pause);
  }

  #drawActiveFilters(): void {
    const filters = this.#columns.flatMap((column) => {
      const condition = this.#query.filters.find((filter) => filter.field === column.field);
      if (!condition) return [];
      const words = filterKind(column)!.describe(column, condition, this.locale);
      return [{ field: column.field, text: `${column.header}: ${words}` }];
    });
    this.#activeFilters.draw(filters, Boolean(this.#query.search));
  }

  /** The user's new choices: their rows, from the top. */
  #choose(query: Query, pause?: number): void {
    this.#query = query;
    // At the top before the new rows are drawn, so that they are drawn for where the user will be.
    this.#scroll.scrollTop = 0;
    this.#source.refresh(pause);
  }

  #sortBy(field: string, add: boolean): void {
    const sort = nextSortOrder(this.#query.sort, field, add);
    this.#choose({ ...this.#query, sort, page: 1 });
    this.#sortNote.textContent = describeSortOrder(sort, this.#columns);
  }

  #drawRows(): void {
    const source = this.#source;
    const current = source.current();
    const page = typeof current === 'string' ? undefined : current;
    // The total can be known before the rows: paging leaves it as it was.
    const total = page?.total ?? source.knownTotal();
    const format = (count: number) => formatValue(count, COUNT, this.locale);
    this.#pager.draw(this.#query, total, format);
    showSortOrder(this.#head, this.#columns, this.#query.sort, format);
    showFilters(this.#head, this.#columns, this.#query.filters);
    this.#drawActiveFilters();
    // Not every row may be drawn, so each says which it is and the table says how many there are, headings included.
    if (total === undefined) this.#table.removeAttribute('aria-rowcount');
    else this.#table.setAttribute('aria-rowcount', String(total + 1));
    // All rows of a Browser source, so that paging does not shift the columns either. A Server source has only the
    // page's, so the columns keep the widths of the first rows it sends.
    const { settlesWidths } = source;
    const fitted = source.widthRows(page);
    if (fitted) this.#columnWidths.fit(fitted, this.#columns, this.locale, Boolean(this.#nested), settlesWidths);
    const first = firstNumber(this.#query);
    const refocus = this.#nestedRows.keepFocus(this.#scroll);
    this.#visibleRows.show(page?.rows ?? [], (row, index) => {
      const drawn = this.#nestedRows.draw(row, first + index, this.#columns, this.#nested);
      if (settlesWidths) holdWidths(drawn[0]!);
      return drawn;
    });
    refocus?.();
    if (current === 'loading') {
      this.#showState('table-loading', '<div class="spinner" aria-hidden="true"></div><div>Loading</div>');
    } else if (current === 'error') {
      this.#showState(
        'table-error',
        '<strong>The rows could not be loaded</strong><div>Check the connection and try again.</div>' +
          '<button type="button" data-testid="table-retry">Try again</button>',
      );
    } else if (current.total === 0) {
      this.#showState('table-empty', '<strong>Nothing found</strong><div>No rows match the search and the filters.</div>');
    } else if (this.#status.firstElementChild?.hasAttribute('data-testid')) {
      // A state gives way to rows. Say so, as new rows are not announced by themselves.
      const note = document.createElement('div');
      note.className = 'announcement';
      note.textContent = 'Rows loaded';
      this.#replaceStatus(note);
    }
    // The headings may have moved with the widths of the new rows.
    this.#filterPanel.place();
  }

  /** The markup is the table's own text. Data never goes through here. */
  #showState(testId: string, markup: string): void {
    if (this.#status.firstElementChild?.getAttribute('data-testid') === testId) return;
    const state = document.createElement('div');
    state.className = 'state';
    state.dataset.testid = testId;
    state.innerHTML = markup;
    this.#replaceStatus(state);
  }

  #replaceStatus(content: HTMLElement): void {
    // The button to try again goes with its state. Hand its focus on to the rows, where no key changes anything.
    if (this.#status.contains(this.shadowRoot!.activeElement)) this.#scroll.focus({ preventScroll: true });
    this.#status.replaceChildren(content);
  }

  #cell(row: Row, column: Column): HTMLTableCellElement {
    const cell = document.createElement('td');
    cell.dataset.testid = 'cell';
    cell.dataset.field = column.field;
    if (column.type === 'number') cell.className = 'number';
    const value = valueOf(row, column.field);
    if (column.type === 'status' && !isEmpty(value)) {
      const color = choiceOf(column, value)?.color ?? 'grey';
      const dot = document.createElement('span');
      dot.className = 'dot';
      dot.ariaHidden = 'true';
      dot.style.backgroundColor = dotColours.includes(color) ? `var(--_${color})` : color;
      cell.append(dot);
    }
    cell.append(formatValue(value, column, this.locale));
    return cell;
  }
}
