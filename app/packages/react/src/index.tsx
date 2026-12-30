import {
  createElement,
  useImperativeHandle,
  useLayoutEffect,
  useMemo,
  useRef,
  type CSSProperties,
  type Ref,
  type RefObject,
} from 'react';
// Loading the module defines <data-table>.
import '../../table/src/index.js';
import type {
  Column,
  DataSource,
  DataTableElement,
  NestedTable,
  PageSize,
  Row,
  TableQuery,
  Theme,
} from '../../table/src/index.js';

export type * from '../../table/src/types.js';
export type { DataTableElement };

export interface DataTableProps {
  columns: readonly Column[];
  /** All rows; the table does the rest. Without rows or a data source it shows loading. */
  rows?: readonly Row[];
  /** Gets one page at a time. The latest function given is used; call `reload()` to ask again. */
  dataSource?: DataSource;
  nested?: NestedTable;
  rowKey?: string;
  /** Any part of the query. Applied when its value changes. */
  query?: Partial<TableQuery>;
  pageSize?: PageSize;
  theme?: Theme;
  locale?: string;
  /** The accessible name of the table. */
  label?: string;
  loading?: boolean;
  error?: boolean;
  /** The user changed the query. */
  onQueryChange?: (query: TableQuery) => void;
  /** The user chose to try again. */
  onRetry?: () => void;
  className?: string;
  style?: CSSProperties;
  /** The element, for `query` and `reload()`. */
  ref?: Ref<DataTableElement>;
}

export function DataTable(props: DataTableProps) {
  const element = useRef<DataTableElement>(null);
  useImperativeHandle(props.ref, () => element.current as DataTableElement, []);

  const handlers = useRef(props);
  useLayoutEffect(() => {
    handlers.current = props;
  });
  useLayoutEffect(() => {
    const table = element.current;
    if (!table) return;
    const changed = (event: CustomEvent<TableQuery>) => handlers.current.onQueryChange?.(event.detail);
    const retry = () => handlers.current.onRetry?.();
    table.addEventListener('data-table-query-change', changed);
    table.addEventListener('data-table-retry', retry);
    return () => {
      table.removeEventListener('data-table-query-change', changed);
      table.removeEventListener('data-table-retry', retry);
    };
  }, []);

  // A new function at every render must not make the table ask again, so the element gets one that stays.
  const source = useMemo<DataSource>(
    () => (query, options) => (handlers.current.dataSource as DataSource)(query, options),
    [],
  );

  // Each property is assigned only when its value changes, so that a re-render leaves the table as it is.
  // Columns, nested tables and the query are plain data, often written in place: they are compared by value.
  useProperty(element, 'nested', useSameValue(props.nested), undefined);
  useProperty(element, 'columns', useSameValue(props.columns), []);
  useProperty(element, 'rowKey', props.rowKey, 'id');
  useProperty(element, 'locale', props.locale, undefined);
  useProperty(element, 'theme', props.theme, 'auto');
  useProperty(element, 'label', props.label, undefined);
  useProperty(element, 'pageSize', props.pageSize, 25);
  useProperty(element, 'query', useSameValue(props.query) as TableQuery | undefined, undefined);
  useProperty(element, 'loading', props.loading, false);
  useProperty(element, 'error', props.error, false);
  useProperty(element, 'dataSource', props.dataSource ? source : undefined, undefined);
  useProperty(element, 'rows', props.rows, undefined);

  return createElement('data-table', { ref: element, className: props.className, style: props.style });
}

/** The same object for as long as its value is the same: the dependency is the value, not the object. */
function useSameValue<T>(value: T): T {
  return useMemo(() => value, [JSON.stringify(value)]);
}

/** Assigns a property of the element; taking a prop away gives the property its default again. */
function useProperty<K extends keyof DataTableElement>(
  element: RefObject<DataTableElement | null>,
  name: K,
  value: DataTableElement[K] | undefined,
  fallback: DataTableElement[K] | undefined,
): void {
  const assigned = useRef(false);
  useLayoutEffect(() => {
    if (!element.current || (value === undefined && !assigned.current)) return;
    assigned.current = value !== undefined;
    element.current[name] = (value ?? fallback) as DataTableElement[K];
  }, [element, name, value]); // fallback is a constant
}
