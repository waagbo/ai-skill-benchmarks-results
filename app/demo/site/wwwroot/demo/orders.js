// The tables of orders, shipments and items, and where their rows come from.
// Used by the plain HTML demo and by the live examples of the documentation.

export const columns = [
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

/** One page of orders from the server, for `table.source`. */
export async function loadPage(query, { signal }) {
  const response = await fetch('/api/orders', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(query),
    signal,
  });
  if (!response.ok) throw new Error(`The server answered ${response.status}.`);
  return response.json();
}

let allOrders;

/** All orders, fetched once. */
export function fetchOrders() {
  allOrders ??= fetch('/data/orders.json')
    .then((response) => {
      if (!response.ok) throw new Error(`The server answered ${response.status}.`);
      return response.json();
    })
    .catch((error) => {
      allOrders = undefined;
      throw error;
    });
  return allOrders;
}

/** Gives a table all orders, showing that they are on their way or could not be fetched. */
export function showAllOrders(table) {
  async function load() {
    table.error = false;
    table.loading = true;
    try {
      table.rows = await fetchOrders();
    } catch (error) {
      console.error(error);
      table.error = true;
    }
    table.loading = false;
  }
  table.addEventListener('retry', load);
  return load();
}
