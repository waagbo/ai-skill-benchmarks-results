'use client';

/** `<DataTable>` for React 19. It renders the `<data-table>` web component. */
import {
  createElement,
  useEffect,
  useImperativeHandle,
  useLayoutEffect,
  useRef,
  type HTMLAttributes,
  type ReactElement,
  type Ref,
} from 'react';
import { DataTableElement } from '../../data-table/src/index.ts';
import type { Column, NestedTable, PageSize, Query, Row, Source } from '../../data-table/src/index.ts';

export type {
  Choice,
  Column,
  ColumnType,
  Filter,
  NestedTable,
  Page,
  PageSize,
  Query,
  Row,
  Sort,
  SortDirection,
  Source,
  StatusColor,
} from '../../data-table/src/index.ts';
export type { DataTableElement };

export interface DataTableProps<TRow extends Row = Row>
  extends Omit<HTMLAttributes<HTMLElement>, 'children' | 'onError'> {
  /** Keep the same array between renders, with a constant or `useMemo`. */
  columns: readonly Column[];
  /** All rows, for a table that does its work in the browser. */
  rows?: readonly TRow[];
  /** Gets one page at a time. A new function asks again, so keep it with `useCallback`. */
  source?: Source<TRow>;
  nested?: NestedTable;
  rowId?: string;
  /** The name of the table for screen readers. */
  label?: string;
  pageSize?: PageSize;
  loading?: boolean;
  error?: boolean;
  onQueryChange?: (query: Query) => void;
  onRetry?: () => void;
  /** The element, for `reload()`. */
  ref?: Ref<DataTableElement>;
}

export function DataTable<TRow extends Row = Row>({
  columns,
  rows,
  source,
  nested,
  rowId,
  label,
  pageSize,
  loading,
  error,
  onQueryChange,
  onRetry,
  ref,
  ...attributes
}: DataTableProps<TRow>): ReactElement {
  const element = useRef<DataTableElement>(null);
  const handlers = useRef({ onQueryChange, onRetry });
  useLayoutEffect(() => {
    handlers.current = { onQueryChange, onRetry };
  });
  useImperativeHandle(ref, () => element.current!, []);

  useEffect(() => {
    const table = element.current!;
    const queryChanged = (event: Event) =>
      handlers.current.onQueryChange?.((event as CustomEvent<Query>).detail);
    const retried = () => handlers.current.onRetry?.();
    table.addEventListener('query-change', queryChanged);
    table.addEventListener('retry', retried);
    return () => {
      table.removeEventListener('query-change', queryChanged);
      table.removeEventListener('retry', retried);
    };
  }, []);

  // One effect for each property, so that only what changed is set again.
  useLayoutEffect(() => void (element.current!.columns = columns), [columns]);
  useLayoutEffect(() => void (element.current!.nested = nested), [nested]);
  useLayoutEffect(() => void (element.current!.rowId = rowId), [rowId]);
  useLayoutEffect(() => void (element.current!.label = label), [label]);
  useLayoutEffect(() => void (element.current!.pageSize = pageSize), [pageSize]);
  useLayoutEffect(() => void (element.current!.loading = loading), [loading]);
  useLayoutEffect(() => void (element.current!.error = error), [error]);
  useLayoutEffect(() => void (element.current!.rows = rows), [rows]);
  useLayoutEffect(() => void (element.current!.source = source as Source | undefined), [source]);

  return createElement('data-table', { ...attributes, ref: element });
}
