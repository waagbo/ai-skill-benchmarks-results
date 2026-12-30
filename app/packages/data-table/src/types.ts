/** A row is a plain object. The column's `field` names the property that a cell shows. */
export type Row = object;

/** What a column holds. It decides the format, the sort order and the filter. */
export type ColumnType = 'text' | 'number' | 'date' | 'status';

/** The colour of the dot in front of a status. The label is always shown next to it. */
export type StatusColor = 'grey' | 'purple' | 'blue' | 'green' | 'orange' | 'red';

/** One value that a status column can have. */
export interface Choice {
  value: string;
  /** The text shown for the value. Default: the value itself. */
  label?: string;
  /** Default: `grey`. */
  color?: StatusColor;
}

export interface Column {
  /** The property of the row that the column shows. */
  field: string;
  /** The column heading. */
  header: string;
  /** Default: `text`. */
  type?: ColumnType;
  /** For numbers: the number of decimals to show. Default: as many as the value has. */
  decimals?: number;
  /**
   * For status: the values in their order. Sorting and the filter list follow this order.
   * Without it, the table takes the values from the rows that it got.
   */
  choices?: readonly (string | Choice)[];
}

/** A table that a row can open to show. */
export interface NestedTable {
  /** The property of the row that holds the nested rows. */
  field: string;
  columns: readonly Column[];
  /** The name of the table for screen readers, such as `Shipments`. */
  label?: string;
  /** The property that identifies a nested row. Default: `id`. */
  rowId?: string;
  /** The table that a nested row can open. */
  nested?: NestedTable;
}

export type SortDirection = 'asc' | 'desc';

export interface Sort {
  field: string;
  direction: SortDirection;
}

/** A filter of one column. A missing end of a range means that there is no limit on that side. */
export type Filter =
  | { type: 'text'; field: string; text: string }
  | { type: 'choices'; field: string; values: string[] }
  | { type: 'number'; field: string; from?: number; to?: number }
  | { type: 'date'; field: string; from?: string; to?: string };

export type PageSize = number | 'all';

/** Everything that decides which rows the table shows. */
export interface Query {
  search: string;
  /** At most one filter for each column, in the order of the columns. */
  filters: Filter[];
  sort: Sort | null;
  /** The first page is 1. */
  page: number;
  pageSize: PageSize;
}

/** One page of rows, as a server returns it. */
export interface Page<TRow extends Row = Row> {
  rows: readonly TRow[];
  /** The number of rows that match the search and the filters, on all pages. */
  total: number;
}

/**
 * Gets one page of rows from a server. The server searches, filters, sorts and pages.
 * The table aborts `signal` when it no longer needs the answer.
 */
export type Source<TRow extends Row = Row> = (
  query: Query,
  options: { signal: AbortSignal },
) => Promise<Page<TRow>>;

export interface DataTableEventMap {
  /** The user changed the search, a filter, the sort order, the page or the page size. */
  'query-change': CustomEvent<Query>;
  /** The user clicked "Try again" after an error. */
  retry: CustomEvent<null>;
}
