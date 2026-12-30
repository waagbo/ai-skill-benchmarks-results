// The columns of the orders, for the plain HTML and React demos.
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

/** @type {import('data-table-react').NestedTable} */
export const nested = {
  field: 'shipments',
  columns: [
    { field: 'id', header: 'Shipment' },
    { field: 'carrier', header: 'Carrier' },
    { field: 'sent', header: 'Sent', type: 'date' },
    { field: 'weight', header: 'Weight (kg)', type: 'number', decimals: 1 },
  ],
  nested: {
    field: 'items',
    columns: [
      { field: 'id', header: 'Item' },
      { field: 'product', header: 'Product' },
      { field: 'quantity', header: 'Quantity', type: 'number', decimals: 0 },
      { field: 'price', header: 'Price', type: 'number', decimals: 2 },
    ],
  },
};
