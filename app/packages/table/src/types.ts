export interface Choice {
  value: string;
  label?: string;
  color?: string;
}

export interface Column {
  field: string;
  header: string;
  /** Default: 'text'. */
  type?: 'text' | 'number' | 'date' | 'status';
  /** Numbers: fixed decimals. Default: as many as the value has, at most 3. */
  decimals?: number;
  /** Required for status. */
  choices?: Choice[];
}

export interface NestedTable {
  /** Property of a row that holds its child rows. */
  field: string;
  /** Name of the nested table, e.g. 'Shipments'. */
  label: string;
  columns: Column[];
  /** Two levels at most. */
  nested?: NestedTable;
}

export type Row = object;

export type Theme = 'auto' | 'light' | 'dark';

export type SortDirection = 'ascending' | 'descending';

export interface SortEntry {
  field: string;
  direction: SortDirection;
}

export type Filter =
  | { field: string; type: 'text'; text: string }
  | { field: string; type: 'choices'; values: string[] }
  | { field: string; type: 'range'; from: number | string | null; to: number | string | null };

export type PageSize = 10 | 25 | 50 | 100 | 'all';

export interface TableQuery {
  search: string;
  filters: Filter[];
  /** The first entry sorts first. Empty: the original order. */
  sort: SortEntry[];
  /** From 1. */
  page: number;
  pageSize: PageSize;
}

export type DataSource = (
  query: TableQuery,
  options: { signal: AbortSignal },
) => Promise<{ rows: object[]; total: number }>;
