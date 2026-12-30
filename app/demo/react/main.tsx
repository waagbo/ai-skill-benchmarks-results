import { useCallback, useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { DataTable } from 'data-table-react';
import { columns, nested } from '../shared/columns.ts';
import { fetchOrders, fromServer, loadOrders } from '../shared/orders.ts';

/** All orders in the browser: the application fetches them and says how that goes. */
function BrowserOrders() {
  const [rows, setRows] = useState<object[]>();
  const [failed, setFailed] = useState(false);
  const load = useCallback(() => {
    setFailed(false);
    fetchOrders().then(setRows, () => setFailed(true));
  }, []);
  useEffect(load, [load]);
  return <DataTable label="Orders" columns={columns} nested={nested} rows={rows} loading={!rows && !failed} error={failed} onRetry={load} />;
}

createRoot(document.getElementById('app')!).render(
  <>
    <h1>Orders</h1>
    {fromServer() ? <DataTable label="Orders" columns={columns} nested={nested} loadRows={loadOrders} /> : <BrowserOrders />}
  </>,
);
