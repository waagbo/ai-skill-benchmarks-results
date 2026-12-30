// <DataTable> for React 19: the <data-table> element, with its properties as props. The table
// is the element's own work; this only hands things over, and the module carries the element.
import { createElement, useImperativeHandle, useLayoutEffect, useRef, type CSSProperties, type ReactElement, type Ref } from 'react';
import { flushSync } from 'react-dom';
// Not the module's index, which also types the tag name: with both packages installed, two
// copies of that would clash.
import { define } from '../../data-table/src/define.ts';
import type { DataTableElement } from '../../data-table/src/element.ts';
import type { Column, Filters, LoadRows, NestedTable, PageSize, SortColumn, View } from '../../data-table/src/types.ts';

export type { DataTableElement };
export type { Choice, Column, ColumnType, Filter, Filters, LoadRows, NestedTable, Page, PageSize, SortColumn, StatusColor, View } from '../../data-table/src/types.ts';

export interface DataTableProps<Row extends object = object> {
  columns: Column[];
  /** All rows, for a table that searches, sorts and pages in the browser. */
  rows?: Row[];
  nested?: NestedTable;
  /** Rows from a server. A different function loads anew, so keep it the same between renders. */
  loadRows?: LoadRows<Row>;
  loading?: boolean;
  error?: boolean;
  /** Names the table for screen readers. */
  label?: string;
  locale?: string;
  theme?: 'light' | 'dark';
  // The view: each is set when its value changes. Left out, the table keeps its own.
  search?: string;
  filters?: Filters;
  sort?: SortColumn[];
  page?: number;
  pageSize?: PageSize;
  /** The user changed the search, a filter, the sort order, the page or rows per page. */
  onViewChange?: (view: View) => void;
  /** "Try again" after `error`. Errors of `loadRows` are tried again by the table itself. */
  onRetry?: () => void;
  ref?: Ref<DataTableElement>;
  id?: string;
  className?: string;
  style?: CSSProperties;
}

define();

export function DataTable<Row extends object = object>(props: DataTableProps<Row>): ReactElement {
  const { columns, rows, nested, loadRows, loading, error, label, locale, theme, search, filters, sort, page, pageSize, onViewChange, onRetry, ref, id, className, style } = props;
  const element = useRef<DataTableElement>(null);
  const callbacks = useRef({ onViewChange, onRetry });
  useImperativeHandle(ref, () => element.current!, []);

  useLayoutEffect(() => {
    callbacks.current = { onViewChange, onRetry };
  });
  useLayoutEffect(() => {
    const table = element.current!;
    // At once, so that state the application hands back is what the table has now, not something
    // that the user has typed past by the time React gets to it.
    const changed = (event: Event) => flushSync(() => callbacks.current.onViewChange?.((event as CustomEvent<View>).detail));
    const retry = () => callbacks.current.onRetry?.();
    table.addEventListener('view-change', changed);
    table.addEventListener('retry', retry);
    return () => {
      table.removeEventListener('view-change', changed);
      table.removeEventListener('retry', retry);
    };
  }, []);

  // Effects run in this order: what the table needs to draw first, then the view, the page last.
  useProperty(element, 'label', label ?? '');
  useProperty(element, 'locale', locale);
  useProperty(element, 'theme', theme);
  useProperty(element, 'columns', columns);
  useProperty(element, 'nested', nested);
  useProperty(element, 'loading', loading ?? false);
  useProperty(element, 'error', error ?? false);
  useProperty(element, 'rows', rows);
  useViewProperty(element, 'search', search);
  useViewProperty(element, 'filters', filters);
  useViewProperty(element, 'sort', sort);
  useViewProperty(element, 'pageSize', pageSize);
  useViewProperty(element, 'page', page);
  useProperty(element, 'loadRows', loadRows as LoadRows | undefined);

  return createElement('data-table', { ref: element, id, class: className, style });
}

type Element = { readonly current: DataTableElement | null };

function useProperty<K extends keyof DataTableElement>(element: Element, name: K, value: DataTableElement[K]): void {
  useLayoutEffect(() => {
    element.current![name] = value;
  }, [element, name, value]);
}

/** A part of the view is only set when the application gives it. */
function useViewProperty<K extends 'search' | 'filters' | 'sort' | 'pageSize' | 'page'>(element: Element, name: K, value: DataTableElement[K] | undefined): void {
  // By content: a filter or sort order written in place is a new object on each render.
  const content = JSON.stringify(value);
  useLayoutEffect(() => {
    if (value !== undefined) element.current![name] = value;
  }, [element, name, content]);
}
