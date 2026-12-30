/** `<data-table>` as a React component. The table itself is the web component. */
import { createElement, useImperativeHandle, useLayoutEffect, useRef, type HTMLAttributes, type ReactElement, type Ref } from 'react';
import {
  DataTableElement,
  type Column,
  type DataSource,
  type NestedTable,
  type PageSize,
  type Query,
} from 'data-table-element';

export { DataTableElement };
export type {
  Column,
  ColumnType,
  DataRequest,
  DataResult,
  DataSource,
  DateFilter,
  Filter,
  Filters,
  NestedTable,
  NumberFilter,
  PageSize,
  Query,
  Sort,
  StatusFilter,
  StatusOption,
  TextFilter,
} from 'data-table-element';

export interface DataTableProps<Row extends object = object> extends Omit<HTMLAttributes<HTMLElement>, 'children'> {
  columns: readonly Column[];
  /** All rows, for searching, filtering, sorting and paging in the browser. */
  rows?: readonly Row[] | undefined;
  /** The tables that rows open to show. */
  nested?: NestedTable | null | undefined;
  /** The property that identifies a row. `id` when left out. */
  rowKey?: string | undefined;
  /**
   * Gets one page at a time, for rows on a server. A new function counts as a new source,
   * so keep it the same between renders, for example with `useCallback`.
   */
  dataSource?: DataSource<Row> | null | undefined;
  /** For `rows`: they are still on their way. */
  loading?: boolean | undefined;
  /** For `rows`: they could not be fetched. */
  error?: boolean | undefined;
  /** 25 when left out. */
  pageSize?: PageSize | undefined;
  /** What the table holds, for screen readers. */
  label?: string | undefined;
  /** The search, filters, sort order, page or page size changed. */
  onQueryChange?: ((query: Query) => void) | undefined;
  /** The user asks to try again after an error. */
  onRetry?: (() => void) | undefined;
  /** The `<data-table>` element, for `reload()`, `clearFilters()` and `setQuery()`. */
  ref?: Ref<DataTableElement<Row>> | undefined;
}

export function DataTable<Row extends object = object>({
  columns,
  rows,
  nested = null,
  rowKey = 'id',
  dataSource = null,
  loading = false,
  error = false,
  pageSize,
  onQueryChange,
  onRetry,
  ref,
  ...attributes
}: DataTableProps<Row>): ReactElement {
  const element = useRef<DataTableElement<Row>>(null);
  useImperativeHandle(ref, () => element.current!, []);

  const handlers = useRef({ onQueryChange, onRetry });
  useLayoutEffect(() => {
    handlers.current = { onQueryChange, onRetry };
  });
  useLayoutEffect(() => {
    const table = element.current!;
    const listeners = new AbortController();
    const { signal } = listeners;
    table.addEventListener('querychange', event => handlers.current.onQueryChange?.((event as CustomEvent<Query>).detail), { signal });
    table.addEventListener('retry', () => handlers.current.onRetry?.(), { signal });
    return () => listeners.abort();
  }, []);

  // Each property is set only when it changes.
  useLayoutEffect(() => {
    element.current!.columns = columns;
  }, [columns]);
  useLayoutEffect(() => {
    element.current!.nested = nested;
  }, [nested]);
  useLayoutEffect(() => {
    element.current!.rowKey = rowKey;
  }, [rowKey]);
  useLayoutEffect(() => {
    element.current!.rows = rows ?? null;
  }, [rows]);
  useLayoutEffect(() => {
    element.current!.dataSource = dataSource;
  }, [dataSource]);
  useLayoutEffect(() => {
    element.current!.loading = loading;
  }, [loading]);
  useLayoutEffect(() => {
    element.current!.error = error;
  }, [error]);
  useLayoutEffect(() => {
    if (pageSize !== undefined) element.current!.pageSize = pageSize;
  }, [pageSize]);

  return createElement('data-table', { ...attributes, ref: element });
}
