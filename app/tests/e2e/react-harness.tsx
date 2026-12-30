// A React application that uses every part of the wrapper, for react-wrapper.spec.ts.
import { useState } from 'react';
import { createRoot } from 'react-dom/client';
import { DataTable, type DataTableElement, type View } from 'data-table-react';

const rows = Array.from({ length: 60 }, (_, i) => ({ id: i + 1, name: `Row ${String(i + 1).padStart(2, '0')}` }));

function App() {
  const [view, setView] = useState<Partial<View>>({ page: 2, pageSize: 10 });
  const [heard, setHeard] = useState<View[]>([]);
  const [failed, setFailed] = useState(false);
  const [retries, setRetries] = useState(0);
  const [locale, setLocale] = useState<string>();
  const [table, setTable] = useState<DataTableElement | null>(null);
  const [read, setRead] = useState('');
  return (
    <>
      <button onClick={() => setView({ search: 'Row 1', page: 1, pageSize: 25 })}>search</button>
      <button onClick={() => setView({ sort: [{ field: 'name', direction: 'desc' }] })}>sort</button>
      <button onClick={() => setFailed(true)}>fail</button>
      <button onClick={() => setLocale('da-DK')}>danish</button>
      <button onClick={() => setRead(JSON.stringify(table!.view))}>read</button>
      <output data-testid="heard">{JSON.stringify(heard)}</output>
      <output data-testid="retries">{retries}</output>
      <output data-testid="read">{read}</output>
      <button onClick={() => setRetries(n => n + 1)}>render again</button>
      {/* Props written in place are new objects on each render, and the same value. */}
      <DataTable className="literal" columns={[{ field: 'name', header: 'Name' }]} rows={rows} sort={[{ field: 'name', direction: 'desc' }]} filters={{ name: { text: 'Row' } }} />
      {/* Columns built anew on every render, as applications often write them. */}
      <DataTable
        ref={setTable}
        label="Harness"
        theme="dark"
        locale={locale}
        className="harness"
        columns={[{ field: 'name', header: 'Name' }]}
        rows={rows}
        error={failed}
        onRetry={() => {
          setFailed(false);
          setRetries(n => n + 1);
        }}
        {...view}
        onViewChange={changed => {
          setHeard(all => [...all, changed]);
          setView(changed);
        }}
      />
    </>
  );
}

createRoot(document.getElementById('app')!).render(<App />);
