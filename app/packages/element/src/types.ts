export type ColumnType = 'text' | 'number' | 'date' | 'status';

export type Theme = 'light' | 'dark';

/** One of the fixed values of a status column. */
export interface Choice {
  value: string;
  /** Shown instead of the value. */
  label?: string;
  /** `grey`, `purple`, `blue`, `green` or `orange`, which follow the theme, or any CSS colour. */
  color?: string;
}

export interface Column {
  field: string;
  header: string;
  /** `text` when left out. */
  type?: ColumnType;
  /** For numbers. */
  decimals?: number;
  /** For status columns, in their own order. */
  choices?: readonly Choice[];
}

export type Row = object;

/** What lies under each row of a table: its Nested table. There are at most two levels of them. */
export interface NestedTable {
  /** The field of a row that holds the rows under it. */
  field: string;
  columns: readonly Column[];
  /** The same again, for the rows of this table. Left out below the second level. */
  nested?: NestedTable | undefined;
}
