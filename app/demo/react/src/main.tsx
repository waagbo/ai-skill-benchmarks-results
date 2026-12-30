import { StrictMode, useCallback, useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { DataTable, type Column, type DataSource, type NestedTable } from 'data-table-react';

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
  status: 'New' | 'Packed' | 'Shipped' | 'Delivered' | 'Returned';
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
    choices: [
      { value: 'New', color: '#8b94a3' },
      { value: 'Packed', color: '#8b5cf6' },
      { value: 'Shipped', color: '#2f7de1' },
      { value: 'Delivered', color: '#1f9d61' },
      { value: 'Returned', color: '#d9632b' },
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

async function readJson<T>(response: Response): Promise<T> {
  if (!response.ok) throw new Error(`The server answered ${response.status}.`);
  return (await response.json()) as T;
}

/** One page of orders. Defined outside the component, so it stays the same function. */
const loadPage: DataSource<Order> = async (query, { signal }) =>
  readJson(
    await fetch('/api/orders', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(query),
      signal,
    }),
  );

/** The server sorts, filters and pages. */
function OrdersFromServer() {
  return <DataTable<Order> label="Orders" columns={columns} nested={nested} source={loadPage} />;
}

/** The table gets all rows and does it itself. */
function OrdersInBrowser() {
  const [orders, setOrders] = useState<Order[]>();
  const [failed, setFailed] = useState(false);

  const load = useCallback(async () => {
    setFailed(false);
    try {
      setOrders(await readJson<Order[]>(await fetch('/data/orders.json')));
    } catch (error) {
      console.error(error);
      setFailed(true);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <DataTable<Order>
      label="Orders"
      columns={columns}
      nested={nested}
      rows={orders}
      loading={!orders && !failed}
      error={failed}
      onRetry={load}
    />
  );
}

const fromServer = new URLSearchParams(location.search).get('source') === 'server';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <h1>Orders</h1>
    {fromServer ? <OrdersFromServer /> : <OrdersInBrowser />}
  </StrictMode>,
);
