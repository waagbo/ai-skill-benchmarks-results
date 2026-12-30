// Draws no table of its own: it renders <data-table> and hands it the props as properties.
import '../../element/src/index.ts';
import { createElement, useImperativeHandle, useLayoutEffect, useRef, type CSSProperties, type Ref } from 'react';
import type { DataTableElement } from '../../element/src/element.ts';
import type { LoadRows } from '../../element/src/query.ts';
import type { Column, NestedTable, Row, Theme } from '../../element/src/types.ts';

export type { Choice, Column, ColumnType, NestedTable, Row, Theme } from '../../element/src/types.ts';
export type { Filter, LoadRows, Page, Query, SortedColumn } from '../../element/src/query.ts';

/** What the `ref` of a DataTable gives. */
export interface DataTableHandle {
  /** Fetches or computes the rows again, with the user's current choices. */
  reload(): void;
}

export interface DataTableProps {
  columns: readonly Column[];
  /** The Nested tables: up to two levels under the rows. */
  nested?: NestedTable | undefined;
  /** Left out means loading; an empty list means nothing found. */
  rows?: readonly Row[] | undefined;
  /**
   * The Server source: fetches one page. When it is set, `rows` is ignored.
   * A new function on every render causes no request; call `reload()` to fetch with it at once.
   */
  loadRows?: LoadRows | undefined;
  /** For a Browser source: the application could not fetch the rows. */
  error?: boolean | undefined;
  /** The user wants to try again, after `error`. */
  onRetry?: (() => void) | undefined;
  ref?: Ref<DataTableHandle> | undefined;
  /** The field that identifies a row, `id` by default. */
  rowId?: string | undefined;
  /** Left out, the table follows the operating system. */
  theme?: Theme | undefined;
  /** The Format language of numbers and dates, such as `nb-NO`. */
  locale?: string | undefined;
  className?: string | undefined;
  style?: CSSProperties | undefined;
}

export function DataTable(props: DataTableProps) {
  const { columns, nested, rows, loadRows, error = false, onRetry, ref, rowId = 'id', theme, locale, className, style } = props;
  const table = useRef<DataTableElement>(null);
  // One effect per property, so that a new columns array does not hand over the rows again.
  useLayoutEffect(() => {
    table.current!.rowId = rowId;
  }, [rowId]);
  useLayoutEffect(() => {
    table.current!.columns = columns;
  }, [columns]);
  useLayoutEffect(() => {
    table.current!.nested = nested;
  }, [nested]);
  useLayoutEffect(() => {
    table.current!.rows = rows;
  }, [rows]);
  useLayoutEffect(() => {
    table.current!.error = error;
  }, [error]);
  useLayoutEffect(() => {
    table.current!.loadRows = loadRows;
  }, [loadRows]);
  useImperativeHandle(ref, () => ({ reload: () => table.current!.reload() }), []);
  // React sets theme and locale itself, before the effects, so the first rows are already in the Format language.
  // React 19 makes `onretry` a listener for the element's `retry` event.
  return createElement('data-table', { ref: table, theme, locale, className, style, onretry: onRetry });
}
