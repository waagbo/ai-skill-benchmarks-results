// The live examples of the documentation page.
import { columns, fetchOrders, fetchPage, nested } from '/shared/orders.js';

const example = (name) => document.querySelector(`#example-${name}`);

const orders = example('orders');
const nestedExample = example('nested');
const theme = example('theme');
const server = example('server');

const products = example('columns');
products.columns = [
  { field: 'name', header: 'Name' },
  {
    field: 'stock',
    header: 'Stock',
    type: 'status',
    choices: [
      { value: 'in', label: 'In stock', color: 'green' },
      { value: 'out', label: 'Sold out', color: 'red' },
    ],
  },
  { field: 'since', header: 'Since', type: 'date' },
  { field: 'price', header: 'Price', type: 'number', decimals: 2 },
];
products.rows = [
  { name: 'Desk lamp', stock: 'in', since: '2026-03-13', price: 349 },
  { name: 'Notebook', stock: 'out', since: null, price: 49 },
];

orders.columns = columns;
orders.nested = nested;
theme.columns = columns;
server.columns = columns;
server.source = fetchPage;
nestedExample.columns = columns.slice(0, 4);
nestedExample.nested = nested;

// The other examples show the same orders, so they are fetched once.
const withOrders = [orders, nestedExample, theme];
async function load() {
  for (const table of withOrders) Object.assign(table, { error: false, loading: true });
  try {
    const rows = await fetchOrders();
    orders.rows = rows;
    theme.rows = rows;
    nestedExample.rows = rows.filter((order) => order.shipments.length > 1).slice(0, 5);
  } catch {
    for (const table of withOrders) table.error = true;
  }
  for (const table of withOrders) table.loading = false;
}
for (const table of withOrders) table.addEventListener('retry', load);
load();

// The contents show the section that is being read.
const links = [...document.querySelectorAll('nav a[href^="#"]')];
const sections = links.map((link) => document.querySelector(link.getAttribute('href')));
function markSection() {
  let current = sections.findLastIndex((section) => section.getBoundingClientRect().top <= 120);
  // The last section may be too short to reach the top of the window.
  if (window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2) {
    current = sections.length - 1;
  }
  links.forEach((link, index) => {
    if (index === Math.max(0, current)) link.setAttribute('aria-current', 'location');
    else link.removeAttribute('aria-current');
  });
}
addEventListener('scroll', markSection, { passive: true });
markSection();
