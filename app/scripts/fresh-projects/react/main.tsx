import { DataTable, type Column, type DataSource, type DataTableElement, type NestedTable, type TableQuery } from 'data-table-react';
import { useRef, useState } from 'react';
import { createRoot } from 'react-dom/client';

const items = Array.from({ length: 30 }, (_, i) => ({ code: `C${i}`, amount: 1234.5 + i, parts: [{ code: `P${i}` }] }));
const visits = Array.from({ length: 30 }, (_, i) => ({
  code: `V${i}`,
  at: `2026-03-0${1 + (i % 2)}T14:30:00`,
  stage: i % 2 ? 'Sent' : 'New',
}));
const visitColumns: Column[] = [
  { field: 'code', header: 'Code' },
  { field: 'at', header: 'At', type: 'date' },
  { field: 'stage', header: 'Stage', type: 'status', choices: [{ value: 'New' }, { value: 'Sent' }] },
];
let loads = 0;

function App() {
  const [query, setQuery] = useState<Partial<TableQuery>>({ pageSize: 10 });
  const [error, setError] = useState(true);
  const [retries, setRetries] = useState(0);
  const [, render] = useState(0);
  const [dropped, setDropped] = useState(false);
  const [typed, setTyped] = useState<Partial<TableQuery>>({});
  const served = useRef<DataTableElement>(null);

  // Written in place on purpose: a re-render must not disturb the table.
  const columns: Column[] = [
    { field: 'code', header: 'Code' },
    { field: 'amount', header: 'Amount', type: 'number', decimals: 1 },
  ];
  const nested: NestedTable = { field: 'parts', label: 'Parts', columns: [{ field: 'code', header: 'Code' }] };
  const load: DataSource = async ({ page }) => {
    loads++;
    setTimeout(() => render(loads));
    return { rows: items.slice((page - 1) * 25, page * 25), total: items.length };
  };

  return (
    <>
      <button id="search" onClick={() => setQuery({ ...query, search: 'C2', page: 1 })}>Search</button>
      <button id="all" onClick={() => setQuery({ ...query, pageSize: 'all', page: 1 })}>All</button>
      <button id="reload" onClick={() => served.current?.reload()}>Reload</button>
      <button id="drop" onClick={() => setDropped(true)}>Drop rows</button>
      <button id="restore" onClick={() => setTyped({ ...typed, pageSize: 25, page: 1 })}>Restore</button>
      <button id="later" onClick={() => setTyped({ filters: [{ field: 'at', type: 'range', from: '2026-03-02T20:00:00', to: null }], page: 1 })}>Later</button>
      <p id="log">
        loads={loads} retries={retries} page={query.page} sorted={query.sort?.length ?? 0}
      </p>
      <DataTable columns={columns} nested={nested} rows={dropped ? undefined : items} rowKey="code" query={query} onQueryChange={setQuery}
        theme="dark" locale="de-DE" label="Things" className="mine" />
      <DataTable ref={served} columns={columns} dataSource={load} label="Served" />
      <DataTable columns={columns} rows={items} label="Host states" error={error} loading={!error && retries > 0}
        onRetry={() => { setError(false); setRetries(retries + 1); }} />
      <DataTable columns={visitColumns} rows={visits} rowKey="code" pageSize={10} query={typed}
        onQueryChange={setTyped} label="Typed" />
    </>
  );
}

const root = document.getElementById('root');
if (root) createRoot(root).render(<App />);
