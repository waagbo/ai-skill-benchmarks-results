// The columns of the orders, for the plain HTML demo, the React demo and the documentation.
import type { Column, NestedTable } from '../../packages/data-table/src/types.ts';

export const columns: Column[] = [
  { field: 'id', header: 'Order', width: 150 },
  { field: 'customer', header: 'Customer', width: 190 },
  { field: 'country', header: 'Country', width: 145 },
  {
    field: 'status',
    header: 'Status',
    type: 'status',
    width: 140,
    choices: [
      { value: 'New', color: 'grey' },
      { value: 'Packed', color: 'purple' },
      { value: 'Shipped', color: 'blue' },
      { value: 'Delivered', color: 'green' },
      { value: 'Returned', color: 'orange' },
    ],
  },
  { field: 'ordered', header: 'Ordered', type: 'date', width: 150 },
  { field: 'delivered', header: 'Delivered', type: 'date', width: 165 },
  { field: 'total', header: 'Total', type: 'number', decimals: 2, width: 140 },
];

export const nested: NestedTable = {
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
