// The orders table, as the plain HTML demo, the React demo and the documentation page use it.

/** @type {import('data-table-react').Column[]} */
export const columns = [
  { field: 'id', header: 'Order' },
  { field: 'customer', header: 'Customer' },
  { field: 'country', header: 'Country' },
  {
    field: 'status',
    header: 'Status',
    type: 'status',
    choices: [
      { value: 'New', color: 'grey' },
      { value: 'Packed', color: 'purple' },
      { value: 'Shipped', color: 'blue' },
      { value: 'Delivered', color: 'green' },
      { value: 'Returned', color: 'orange' },
    ],
  },
  { field: 'ordered', header: 'Ordered', type: 'date' },
  { field: 'delivered', header: 'Delivered', type: 'date' },
  { field: 'total', header: 'Total', type: 'number', decimals: 2 },
];

/** The shipments of an order, and the items of a shipment. */
/** @type {import('data-table-react').NestedTable} */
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

/** All orders, for a table that does its work in the browser. */
export async function fetchOrders() {
  const response = await fetch('/data/orders.json');
  if (!response.ok) throw new Error(`The server answered ${response.status}.`);
  return response.json();
}

/**
 * One page of orders from the server: a `source` for the table.
 *
 * @type {import('data-table-react').Source}
 */
export async function fetchPage(query, { signal }) {
  const response = await fetch('/api/orders', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(query),
    // A server that does not answer is one that cannot be reached.
    signal: AbortSignal.any([signal, AbortSignal.timeout(30_000)]),
  });
  if (!response.ok) throw new Error(`The server answered ${response.status}.`);
  return response.json();
}
