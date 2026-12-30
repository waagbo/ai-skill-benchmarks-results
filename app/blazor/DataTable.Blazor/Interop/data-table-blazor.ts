/** Connects a `<data-table>` element to its Blazor component. */
import './data-table.js';
import type { DataRequest, DataResult, DataSource, DataTableElement, Query } from 'data-table-element';

/** The .NET object behind the component. */
interface DotNet {
  invokeMethodAsync<T>(method: string, ...args: unknown[]): Promise<T>;
}

interface Changes {
  /** Whether the rows come from the `DataSource` of the component. */
  server?: boolean;
  pageSize?: number;
  [property: string]: unknown;
}

/** .NET wants the `type` of a filter first, and 0 is its "all rows". */
function toDotNet({ filters, pageSize, sort, search, page }: Query) {
  return {
    search,
    filters: Object.fromEntries(Object.entries(filters).map(([field, { type, ...rest }]) => [field, { type, ...rest }])),
    sort,
    page,
    pageSize: pageSize === 'all' ? 0 : pageSize,
  };
}

export function connect(table: DataTableElement, dotNet: DotNet) {
  const listeners = new AbortController();
  const { signal } = listeners;
  table.addEventListener('querychange', event => void dotNet.invokeMethodAsync('QueryChanged', toDotNet((event as CustomEvent<Query>).detail)), { signal });
  table.addEventListener('retry', () => void dotNet.invokeMethodAsync('Retry'), { signal });

  let loads = 0;
  const load: DataSource = async (request: DataRequest) => {
    const id = ++loads;
    request.signal.addEventListener('abort', () => void dotNet.invokeMethodAsync('CancelLoad', id));
    return await dotNet.invokeMethodAsync<DataResult>('Load', id, toDotNet(request));
  };

  return {
    update({ server, pageSize, ...properties }: Changes): void {
      Object.assign(table, properties);
      // A new function tells the table that the source is another one.
      if (server !== undefined) table.dataSource = server ? request => load(request) : null;
      if (pageSize !== undefined) table.pageSize = pageSize === 0 ? 'all' : pageSize;
    },
    reload: (): void => table.reload(),
    clearFilters: (): void => table.clearFilters(),
    dispose(): void {
      listeners.abort();
      table.dataSource = null;
    },
  };
}
