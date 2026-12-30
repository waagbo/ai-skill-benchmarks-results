// The "Orders" table of the demos: its columns and nested tables.

export const statuses = [
  { value: 'New', color: '#8a94a3' },
  { value: 'Packed', color: '#8b5cf6' },
  { value: 'Shipped', color: '#2f7de1' },
  { value: 'Delivered', color: '#1f9d61' },
  { value: 'Returned', color: '#e0662a' },
];

export const columns = [
  { field: 'id', header: 'Order' },
  { field: 'customer', header: 'Customer' },
  { field: 'country', header: 'Country' },
  { field: 'status', header: 'Status', type: 'status', choices: statuses },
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
      { field: 'quantity', header: 'Quantity', type: 'number' },
      { field: 'price', header: 'Price', type: 'number', decimals: 2 },
    ],
  },
};
