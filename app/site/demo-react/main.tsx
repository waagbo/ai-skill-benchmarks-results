import { DataTable, type Row } from 'data-table-react';
import { useCallback, useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { columns, nested } from '../shared/orders.js';
import { fetchOrders, fromServer, queryOrders } from '../shared/source.js';

const server = fromServer();

function Demo() {
  const [rows, setRows] = useState<Row[]>();
  const [error, setError] = useState(false);

  const load = useCallback(async () => {
    if (server) return;
    setError(false);
    try {
      setRows(await fetchOrders());
    } catch {
      setError(true);
    }
  }, []);

  useEffect(() => void load(), [load]);

  return (
    <>
      <h1>Orders</h1>
      <DataTable
        columns={columns}
        nested={nested}
        rows={rows}
        // With a data source, the table handles loading, errors and trying again itself.
        dataSource={server ? queryOrders : undefined}
        error={error}
        onRetry={() => void load()}
        label="Orders"
      />
    </>
  );
}

const root = document.getElementById('root');
if (root) createRoot(root).render(<Demo />);
