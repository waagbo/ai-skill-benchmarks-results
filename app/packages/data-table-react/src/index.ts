'use client';

import { createElement, useImperativeHandle, useLayoutEffect, useRef, type CSSProperties, type ReactElement, type Ref } from 'react';
import type { Column, DataSource, DataTableElement, NestedTable, PageSize, Query } from 'data-table-element';
// Defines <data-table>.
import 'data-table-element';

export type {
  Choice,
  ChoicesFilter,
  Column,
  ColumnType,
  DataSource,
  DataTableElement,
  DateFilter,
  Filter,
  NestedTable,
  NumberFilter,
  Page,
  PageSize,
  Query,
  Sort,
  SortDirection,
  TextFilter,
} from 'data-table-element';
export { queryRows } from 'data-table-element';

export interface DataTableProps<Row extends object> {
  columns: ReadonlyArray<Column>;
  /** All rows. The table searches, filters, sorts and pages them itself. */
  rows?: ReadonlyArray<Row> | undefined;
  /**
   * Gives one page at a time from a server. Keep the same function between renders
   * (define it outside the component or use `useCallback`): a new one loads the rows again.
   */
  source?: DataSource<Row> | undefined;
  nested?: NestedTable | undefined;
  /** The property that identifies a row. Default: `id`. */
  rowId?: string | undefined;
  /** The rows per page to start with. Default: 25. */
  pageSize?: PageSize | undefined;
  /** The accessible name of the table. */
  label?: string | undefined;
  /** With `rows`: they are still being fetched. */
  loading?: boolean | undefined;
  /** With `rows`: they could not be fetched. */
  error?: boolean | undefined;
  /** The user has changed the search, a filter, the sort order or the page. */
  onQueryChange?: ((query: Query) => void) | undefined;
  /** The user wants to try again after an error. */
  onRetry?: (() => void) | undefined;
  /** The element, for `reload()` and `query`. */
  ref?: Ref<DataTableElement> | undefined;
  id?: string | undefined;
  className?: string | undefined;
  style?: CSSProperties | undefined;
}

export function DataTable<Row extends object>(props: DataTableProps<Row>): ReactElement {
  const { columns, rows, source, nested, rowId, pageSize, label, loading, error, onQueryChange, onRetry } = props;
  const element = useRef<DataTableElement>(null);
  useImperativeHandle(props.ref, () => element.current as DataTableElement, []);

  // The element takes objects and functions as properties, so they are set here
  // and not as attributes in the markup.
  useLayoutEffect(() => {
    element.current!.columns = columns;
  }, [columns]);
  useLayoutEffect(() => {
    element.current!.nested = nested;
  }, [nested]);
  useLayoutEffect(() => {
    element.current!.rowId = rowId;
  }, [rowId]);
  useLayoutEffect(() => {
    element.current!.label = label;
  }, [label]);
  useLayoutEffect(() => {
    if (pageSize !== undefined) element.current!.pageSize = pageSize;
  }, [pageSize]);
  useLayoutEffect(() => {
    element.current!.loading = loading;
  }, [loading]);
  useLayoutEffect(() => {
    element.current!.error = error;
  }, [error]);
  useLayoutEffect(() => {
    element.current!.source = source as DataSource | undefined;
  }, [source]);
  // After the source, which makes the element ignore rows.
  useLayoutEffect(() => {
    element.current!.rows = rows;
  }, [rows]);

  useLayoutEffect(() => {
    const table = element.current!;
    const changed = (event: Event) => onQueryChange?.((event as CustomEvent<Query>).detail);
    const retry = () => onRetry?.();
    table.addEventListener('querychange', changed);
    table.addEventListener('retry', retry);
    return () => {
      table.removeEventListener('querychange', changed);
      table.removeEventListener('retry', retry);
    };
  }, [onQueryChange, onRetry]);

  return createElement('data-table', {
    ref: element,
    id: props.id,
    className: props.className,
    style: props.style,
    // The element adds attributes of its own, which React would report as a mismatch.
    suppressHydrationWarning: true,
  });
}
