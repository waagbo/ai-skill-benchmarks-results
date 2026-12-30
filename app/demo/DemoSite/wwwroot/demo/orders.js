// How the orders are shown and fetched. Used by the plain HTML demo and the documentation.

export const columns = [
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

export const nested = {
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

let all;

/** All orders at once. The file is fetched once and shared; a failure is not remembered. */
export function fetchAllOrders() {
  all ??= fetch('/data/orders.json', { signal: AbortSignal.timeout(30_000) })
    .then(response => {
      if (!response.ok) throw new Error(`The server answered ${response.status}`);
      return response.json();
    })
    .catch(error => {
      all = undefined;
      throw error;
    });
  return all;
}

/** A data source: one page at a time from the server. */
export async function fetchOrdersPage({ signal, ...query }) {
  const response = await fetch('/api/orders', {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify(query),
    // A server that does not answer must not leave the table loading for ever.
    signal: AbortSignal.any([signal, AbortSignal.timeout(30_000)]),
  });
  if (!response.ok) throw new Error(`The server answered ${response.status}`);
  return response.json();
}
