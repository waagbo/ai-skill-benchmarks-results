import { DataTable } from 'data-table-react';
import { useCallback, useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { columns, fetchOrders, fetchPage, nested } from '../shared/orders.js';

interface Order {
  id: string;
}

/** The table gets all orders and does the rest itself. */
function OrdersInBrowser() {
  const [orders, setOrders] = useState<Order[]>();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError(false);
    try {
      setOrders(await fetchOrders());
    } catch {
      setError(true);
    }
    setLoading(false);
  }, []);
  useEffect(() => void load(), [load]);

  return (
    <DataTable
      label="Orders"
      columns={columns}
      nested={nested}
      rows={orders}
      loading={loading}
      error={error}
      onRetry={load}
    />
  );
}

/** The server does the work, and the table asks for one page at a time. */
function OrdersFromServer() {
  return <DataTable label="Orders" columns={columns} nested={nested} source={fetchPage} />;
}

const server = new URLSearchParams(location.search).get('source') === 'server';

createRoot(document.getElementById('root')!).render(
  <>
    <h1>Orders</h1>
    {server ? <OrdersFromServer /> : <OrdersInBrowser />}
  </>,
);
