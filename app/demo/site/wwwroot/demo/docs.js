// The live examples of the documentation.
import { queryRows } from '/data-table.js';
import { columns, fetchOrders, nested, showAllOrders } from '/demo/orders.js';

const element = (id) => document.getElementById(id);

// The orders.
const orders = element('orders');
orders.columns = columns;
orders.nested = nested;
showAllOrders(orders);

// One column of every type.
const productColumns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number', decimals: 2 },
  { field: 'added', header: 'Added', type: 'date' },
  {
    field: 'stock',
    header: 'Stock',
    type: 'status',
    choices: [
      { value: 'in', label: 'In stock', color: '#1f9d61' },
      { value: 'out', label: 'Sold out', color: '#d9632b' },
    ],
  },
];
const products = [
  { id: 'P1', name: 'Desk lamp', price: 349, added: '2026-02-03', stock: 'in' },
  { id: 'P2', name: 'Notebook', price: 49, added: '2026-05-21', stock: 'out' },
  { id: 'P3', name: 'Water bottle', price: 149.5, added: null, stock: 'in' },
];
for (const id of ['products', 'themed']) {
  element(id).columns = productColumns;
  element(id).rows = products;
}

// Nested tables with little data.
const small = element('nested');
small.columns = [
  { field: 'id', header: 'Order' },
  { field: 'customer', header: 'Customer' },
];
small.nested = {
  field: 'shipments',
  label: 'Shipments',
  columns: [
    { field: 'id', header: 'Shipment' },
    { field: 'sent', header: 'Sent', type: 'date' },
  ],
  nested: {
    field: 'items',
    label: 'Items',
    columns: [
      { field: 'id', header: 'Item' },
      { field: 'quantity', header: 'Quantity', type: 'number' },
    ],
  },
};
small.rows = [
  {
    id: 'ORD-1',
    customer: 'Nordby Toys',
    shipments: [
      { id: 'SHP-1', sent: '2026-06-09', items: [{ id: 'ITM-1', quantity: 8 }, { id: 'ITM-2', quantity: 1 }] },
      { id: 'SHP-2', sent: '2026-06-10', items: [] },
    ],
  },
  { id: 'ORD-2', customer: 'Berg Books', shipments: [] },
];

// A source that stands in for a server.
const unreachable = element('unreachable');
const fromSource = element('from-source');
fromSource.columns = columns;
fromSource.source = async (query, { signal }) => {
  await new Promise((resolve, reject) => {
    const timer = setTimeout(resolve, 600);
    signal.addEventListener('abort', () => {
      clearTimeout(timer);
      reject(signal.reason);
    });
  });
  if (unreachable.checked) throw new TypeError('Failed to fetch (made up by the example)');
  return queryRows(await fetchOrders(), columns, query);
};
unreachable.addEventListener('change', () => fromSource.reload());

element('dark').addEventListener('change', (event) => {
  element('themed').classList.toggle('dark', event.target.checked);
});

// Marks the section being read in the contents.
const links = new Map([...document.querySelectorAll('.sidebar a[href^="#"]')].map((a) => [a.hash.slice(1), a]));
const mark = () => {
  let current = links.keys().next().value;
  for (const id of links.keys()) {
    if (element(id).getBoundingClientRect().top <= 120) current = id;
  }
  for (const [id, link] of links) {
    if (id === current) link.setAttribute('aria-current', 'location');
    else link.removeAttribute('aria-current');
  }
};
addEventListener('scroll', mark, { passive: true });
mark();
