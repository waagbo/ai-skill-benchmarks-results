/** The public types of the table. */

export type ColumnType = 'text' | 'number' | 'date' | 'status';

/** One value a status column can have. */
export interface Choice {
  value: string;
  /** Shown instead of the value. */
  label?: string | null | undefined;
  /** Colour of the dot in front of the label. */
  color?: string | null | undefined;
}

export interface Column {
  /** The property of a row that holds the value. */
  field: string;
  /** The column heading. */
  header: string;
  /** Decides how values are formatted, sorted and filtered. Default: `text`. */
  type?: ColumnType | null | undefined;
  /** Number columns: the number of decimals. By default a value is shown as it is. */
  decimals?: number | null | undefined;
  /** Status columns: the possible values. A plain string is a value without a colour. */
  choices?: ReadonlyArray<Choice | string> | null | undefined;
}

/** A table that opens below a row. */
export interface NestedTable {
  /** The property of the parent row that holds the rows of this table. */
  field: string;
  columns: ReadonlyArray<Column>;
  /** A table below the rows of this table. */
  nested?: NestedTable | null | undefined;
  /** What the rows are, for screen readers: "Shipments". */
  label?: string | null | undefined;
  /** The property that identifies a row. Default: `id`. */
  rowId?: string | null | undefined;
}

export type SortDirection = 'asc' | 'desc';

export interface Sort {
  field: string;
  direction: SortDirection;
}

export interface TextFilter {
  type: 'text';
  field: string;
  value: string;
}

export interface ChoicesFilter {
  type: 'choices';
  field: string;
  values: string[];
}

export interface NumberFilter {
  type: 'number';
  field: string;
  from: number | null;
  to: number | null;
}

export interface DateFilter {
  type: 'date';
  field: string;
  /** `YYYY-MM-DD` */
  from: string | null;
  /** `YYYY-MM-DD` */
  to: string | null;
}

export type Filter = TextFilter | ChoicesFilter | NumberFilter | DateFilter;

/** Everything that decides which rows are shown. A server gets this as it is. */
export interface Query {
  search: string;
  /** In the order of the columns. Only filters with something to filter by. */
  filters: Filter[];
  sort: Sort | null;
  /** Starts at 1. */
  page: number;
  /** `null` when all rows are asked for. */
  pageSize: number | null;
}

export interface Page<Row = object> {
  rows: ReadonlyArray<Row>;
  /** The number of rows that match the search and the filters, on all pages. */
  total: number;
}

/** Gives one page of rows from a server. Throw when the server cannot be reached. */
export type DataSource<Row = object> = (
  query: Query,
  options: { signal: AbortSignal },
) => Promise<Page<Row>>;

export type PageSize = 10 | 25 | 50 | 100 | 'all';
