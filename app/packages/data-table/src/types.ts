/** The public types of `<data-table>`. */

export type ColumnType = 'text' | 'number' | 'date' | 'status';

export interface StatusOption {
  /** The value in the row. */
  value: string;
  /** What the user reads. The value when left out. */
  label?: string | null;
  /** Colour of the dot. The label is always shown too. */
  color?: string | null;
}

export interface Column {
  /** Property of the row. */
  field: string;
  /** Text of the column heading. */
  header: string;
  /** `text` when left out. */
  type?: ColumnType | null;
  /** Number columns: the number of decimals to show. */
  decimals?: number | null;
  /** Status columns: the choices, in the order in which they sort. */
  options?: readonly StatusOption[] | null;
  /** `true` when left out. */
  sortable?: boolean | null;
  /** `true` when left out. Nested tables never have filters. */
  filterable?: boolean | null;
  /** CSS width of the column. */
  width?: string | null;
}

export interface NestedTable {
  /** Property of the parent row that holds the child rows. */
  field: string;
  columns: readonly Column[];
  /** What the child rows are, such as "Shipments". Used to name the table and the button. */
  label?: string | null;
  /** Property that identifies a child row. `id` when left out. */
  rowKey?: string | null;
  /** A table below the rows of this one. */
  nested?: NestedTable | null;
}

export interface Sort {
  field: string;
  direction: 'asc' | 'desc';
}

export interface TextFilter {
  type: 'text';
  value: string;
}

export interface StatusFilter {
  type: 'status';
  values: string[];
}

export interface NumberFilter {
  type: 'number';
  from?: number | null;
  to?: number | null;
}

export interface DateFilter {
  type: 'date';
  /** `YYYY-MM-DD` */
  from?: string | null;
  /** `YYYY-MM-DD` */
  to?: string | null;
}

export type Filter = TextFilter | StatusFilter | NumberFilter | DateFilter;

/** The active filters, by field. */
export type Filters = Record<string, Filter>;

export type PageSize = number | 'all';

/** Everything that decides which rows are shown. */
export interface Query {
  search: string;
  filters: Filters;
  sort: Sort | null;
  /** The first page is 1. */
  page: number;
  pageSize: PageSize;
}

export interface DataRequest extends Query {
  /** Aborted when the answer is no longer wanted. */
  signal: AbortSignal;
}

export interface DataResult<Row extends object = object> {
  /** The rows of the requested page. */
  rows: readonly Row[];
  /** The number of rows that match the search and the filters. */
  total: number;
}

export type DataSource<Row extends object = object> = (request: DataRequest) => Promise<DataResult<Row>>;
