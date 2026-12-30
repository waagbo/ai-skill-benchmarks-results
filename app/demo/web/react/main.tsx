import { DataTable, type DataTableHandle, type Row } from 'data-table-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { columns, nested } from '../columns.js';
import { fetchOrders, fetchPage, serverSource, testControls } from '../source.js';

/** Browser source: the application fetches all orders, and says so when that fails. */
function AllOrders() {
  const [orders, setOrders] = useState<Row[]>();
  const [failed, setFailed] = useState(false);
  const load = useCallback(() => {
    setFailed(false);
    void fetchOrders().then(setOrders, () => setFailed(true));
  }, []);
  useEffect(load, [load]);
  return <DataTable columns={columns} nested={nested} rows={orders} error={failed} onRetry={load} />;
}

/** Server source: the table asks for one page at a time. */
function PagesOfOrders() {
  const table = useRef<DataTableHandle>(null);
  const [requests, setRequests] = useState(0);
  return (
    <>
      {testControls && (
        <p>
          <button type="button" onClick={() => table.current!.reload()}>
            Reload
          </button>{' '}
          <span>Requests: {requests}</span>
        </p>
      )}
      <DataTable
        ref={table}
        columns={columns}
        nested={nested}
        loadRows={(query, signal) => {
          setRequests((count) => count + 1);
          return fetchPage(query, signal);
        }}
      />
    </>
  );
}

createRoot(document.getElementById('app')!).render(serverSource ? <PagesOfOrders /> : <AllOrders />);
