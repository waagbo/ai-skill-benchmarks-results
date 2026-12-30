/** The column types: text, number, date and status (a list of choices). */
export type ColumnType = 'text' | 'number' | 'date' | 'status';

/** The colour of the dot beside a status. Each has a CSS custom property. */
export type StatusColor = 'grey' | 'purple' | 'blue' | 'green' | 'orange';

export interface Choice {
  value: string;
  /** Shown instead of the value. */
  label?: string;
  color?: StatusColor;
}

export interface Column {
  /** The property of a row that the column shows. */
  field: string;
  header: string;
  /** Default `text`. */
  type?: ColumnType;
  /** Number columns: how many decimals. Without it, a number shows the ones it has. */
  decimals?: number;
  /** Status columns: the choices, in the order in which they sort. */
  choices?: Choice[];
  /** Width in pixels. */
  width?: number;
}

/** A table inside an opened row. */
export interface NestedTable {
  /** The property of a row that holds its child rows. */
  field: string;
  columns: Column[];
  /** Names the table for screen readers, for example `Shipments`. */
  label?: string;
  nested?: NestedTable;
}

/** The filter of one column. Which members count depends on the column type. */
export interface Filter {
  /** Text columns: the text to find. */
  text?: string;
  /** Status columns: the chosen values. */
  values?: string[];
  /** Number and date columns: the ends of the range, both included. Dates are `YYYY-MM-DD`. */
  from?: number | string;
  to?: number | string;
}

/** The active filters, by field. */
export type Filters = Record<string, Filter>;

export interface SortColumn {
  field: string;
  direction: 'asc' | 'desc';
}

export type PageSize = 10 | 25 | 50 | 100 | 'all';

/** What the table shows: an application can read and set all of it. */
export interface View {
  search: string;
  filters: Filters;
  /** The first column first. Empty is the original order. */
  sort: SortColumn[];
  /** 1 is the first page. */
  page: number;
  pageSize: PageSize;
}

/** One page from a server: its rows, and how many rows match in all. */
export interface Page<Row = object> {
  rows: Row[];
  total: number;
}

export type LoadRows<Row = object> = (query: View, options: { signal: AbortSignal }) => Promise<Page<Row>>;
