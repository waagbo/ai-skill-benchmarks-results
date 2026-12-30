// @vitest-environment happy-dom
import { act, createRef, StrictMode } from 'react';
import { createRoot, type Root } from 'react-dom/client';
import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { DataTableElement, type Column, type DataSource } from '../../table/src/index.js';
import { DataTable, type DataTableProps } from '../src/index.js';

const columns = (): Column[] => [{ field: 'id', header: 'Id' }];
const nested = () => ({ field: 'parts', label: 'Parts', columns: columns() });
const rows = Array.from({ length: 30 }, (_, i) => ({ id: `r${i}`, parts: [{ id: `p${i}` }] }));

let host: HTMLDivElement;
let root: Root;

beforeEach(() => {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true });
  host = document.body.appendChild(document.createElement('div'));
  root = createRoot(host);
});
afterEach(() => {
  act(() => root.unmount());
  host.remove();
  vi.restoreAllMocks();
});

async function render(props: DataTableProps): Promise<DataTableElement> {
  await act(async () => root.render(<DataTable {...props} />));
  return host.querySelector('data-table') as DataTableElement;
}

describe('DataTable', () => {
  test('passes its props to the element', async () => {
    const ref = createRef<DataTableElement>();
    const element = await render({
      columns: columns(),
      rows,
      rowKey: 'id',
      pageSize: 10,
      theme: 'dark',
      locale: 'de-DE',
      label: 'Rows',
      loading: true,
      className: 'mine',
      style: { width: '10px' },
      ref,
    });

    expect(element.columns).toEqual(columns());
    expect(element.rows).toBe(rows);
    expect([element.pageSize, element.theme, element.locale, element.label, element.loading]).toEqual([
      10,
      'dark',
      'de-DE',
      'Rows',
      true,
    ]);
    expect([element.getAttribute('class'), element.style.width]).toEqual(['mine', '10px']);
    expect(ref.current).toBe(element);
  });

  test('keeps the table as it is when the host renders again with equal values', async () => {
    const setColumns = vi.spyOn(DataTableElement.prototype, 'columns', 'set');
    const setRows = vi.spyOn(DataTableElement.prototype, 'rows', 'set');
    const props = () => ({
      columns: columns(),
      nested: nested(),
      rows,
      query: { page: 2, pageSize: 10 as const },
    });
    const element = await render(props());
    element.shadowRoot?.querySelector<HTMLButtonElement>('[data-testid="open-button"]')?.click();
    await act(async () => {
      element.query = { page: 3 };
    });
    await render(props());

    expect(setColumns).toHaveBeenCalledTimes(1);
    expect(setRows).toHaveBeenCalledTimes(1);
    expect(element.query.page).toBe(3);
    await act(async () => {
      element.query = { page: 2 };
    });
    expect(element.shadowRoot?.querySelector('[aria-expanded="true"]')).not.toBeNull();
  });

  test('applies a query when its value changes', async () => {
    const element = await render({ columns: columns(), rows, query: { search: 'r1' } });
    expect(element.query.search).toBe('r1');

    await render({ columns: columns(), rows, query: { search: 'r2' } });
    expect(element.query.search).toBe('r2');
  });

  test('reports the changes the user makes to the latest handler', async () => {
    const first = vi.fn();
    const second = vi.fn();
    const onRetry = vi.fn();
    const element = await render({ columns: columns(), rows, onQueryChange: first, onRetry });
    await render({ columns: columns(), rows, onQueryChange: second, onRetry });
    element.shadowRoot?.querySelector<HTMLButtonElement>('[data-testid="page-next"]')?.click();
    element.dispatchEvent(new CustomEvent('data-table-retry'));

    expect(first).not.toHaveBeenCalled();
    expect(second).toHaveBeenCalledWith(expect.objectContaining({ page: 2 }));
    expect(onRetry).toHaveBeenCalledTimes(1);
  });

  test('does not reload for a data source that is a new function at every render', async () => {
    const reply = () => Promise.resolve({ rows: [], total: 0 });
    const first = vi.fn<DataSource>(reply);
    const second = vi.fn<DataSource>(reply);
    const element = await render({ columns: columns(), dataSource: first });
    await render({ columns: columns(), dataSource: second });
    expect([first.mock.calls.length, second.mock.calls.length]).toEqual([1, 0]);

    await act(async () => element.reload());
    expect(second).toHaveBeenCalledTimes(1);
  });

  test('goes back to the defaults when props are taken away', async () => {
    const element = await render({
      columns: columns(),
      rows,
      dataSource: () => Promise.resolve({ rows: [], total: 0 }),
      theme: 'dark',
      label: 'Rows',
      error: true,
    });
    await render({ columns: columns(), rows });

    expect([element.dataSource, element.theme, element.label, element.error]).toEqual([
      undefined,
      'auto',
      undefined,
      false,
    ]);
  });

  test('works in strict mode', async () => {
    await act(async () =>
      root.render(
        <StrictMode>
          <DataTable columns={columns()} rows={rows} />
        </StrictMode>,
      ),
    );

    const element = host.querySelector('data-table');
    expect(element?.shadowRoot?.querySelectorAll('[data-testid="row"]')).toHaveLength(25);
  });
});
