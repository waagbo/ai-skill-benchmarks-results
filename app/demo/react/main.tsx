import { DataTable, type Column, type DataRequest, type DataResult, type NestedTable } from 'data-table-react';
import { StrictMode, useCallback, useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';

interface Item {
  id: string;
  product: string;
  quantity: number;
  price: number;
}
interface Shipment {
  id: string;
  carrier: string;
  sent: string;
  weight: number;
  items: Item[];
}
interface Order {
  id: string;
  customer: string;
  country: string;
  status: string;
  ordered: string;
  delivered: string | null;
  total: number;
  shipments: Shipment[];
}

const columns: Column[] = [
  { field: 'id', header: 'Order' },
  { field: 'customer', header: 'Customer' },
  { field: 'country', header: 'Country' },
  {
    field: 'status',
    header: 'Status',
    type: 'status',
    options: [
      { value: 'New', color: '#8a94a6' },
      { value: 'Packed', color: '#8b5cf6' },
      { value: 'Shipped', color: '#2b7de9' },
      { value: 'Delivered', color: '#1a9e5c' },
      { value: 'Returned', color: '#e2621b' },
    ],
  },
  { field: 'ordered', header: 'Ordered', type: 'date' },
  { field: 'delivered', header: 'Delivered', type: 'date' },
  { field: 'total', header: 'Total', type: 'number', decimals: 2 },
];

const nested: NestedTable = {
  field: 'shipments',
  label: 'Shipments',
  columns: [
    { field: 'id', header: 'Shipment' },
    { field: 'carrier', header: 'Carrier' },
    { field: 'sent', header: 'Sent', type: 'date' },
    { field: 'weight', header: 'Weight (kg)', type: 'number', decimals: 1 },
  ],
  nested: {
    field: 'items',
    label: 'Items',
    columns: [
      { field: 'id', header: 'Item' },
      { field: 'product', header: 'Product' },
      { field: 'quantity', header: 'Quantity', type: 'number', decimals: 0 },
      { field: 'price', header: 'Price', type: 'number', decimals: 2 },
    ],
  },
};

/** A data source: one page at a time from the server. */
async function fetchOrdersPage({ signal, ...query }: DataRequest): Promise<DataResult<Order>> {
  const response = await fetch('/api/orders', {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify(query),
    // A server that does not answer must not leave the table loading for ever.
    signal: AbortSignal.any([signal, AbortSignal.timeout(30_000)]),
  });
  if (!response.ok) throw new Error(`The server answered ${response.status}`);
  return (await response.json()) as DataResult<Order>;
}

/** All orders in the browser. */
function BrowserOrders() {
  const [orders, setOrders] = useState<Order[]>();
  const [error, setError] = useState(false);

  const load = useCallback(async () => {
    setError(false);
    setOrders(undefined);
    try {
      const response = await fetch('/data/orders.json', { signal: AbortSignal.timeout(30_000) });
      if (!response.ok) throw new Error(`The server answered ${response.status}`);
      setOrders((await response.json()) as Order[]);
    } catch {
      setError(true);
    }
  }, []);
  useEffect(() => void load(), [load]);

  return (
    <DataTable
      label="Orders"
      columns={columns}
      nested={nested}
      rows={orders}
      loading={!orders && !error}
      error={error}
      onRetry={load}
    />
  );
}

const server = new URLSearchParams(location.search).get('source') === 'server';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    {server ? <DataTable label="Orders" columns={columns} nested={nested} dataSource={fetchOrdersPage} /> : <BrowserOrders />}
  </StrictMode>,
);
