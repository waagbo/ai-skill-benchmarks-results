// The live examples of the documentation, and the marking of the section in view.
import '/data-table.js';
import { columns, nested, statuses } from '/shared/orders.js';
import { fetchOrders, queryOrders } from '/shared/source.js';

const table = (id) => document.getElementById(id);

const orders = table('example-orders');
orders.columns = columns;
orders.nested = nested;
const load = async () => {
  orders.loading = true;
  orders.error = false;
  try {
    orders.rows = await fetchOrders();
  } catch {
    orders.error = true;
  }
  orders.loading = false;
};
orders.addEventListener('data-table-retry', load);
load();

const products = table('example-products');
products.columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number', decimals: 2 },
  { field: 'added', header: 'Added', type: 'date' },
  { field: 'stock', header: 'Stock', type: 'status', choices: statuses.slice(2, 4).concat(statuses[0]) },
];
products.rows = [
  { id: 1, name: 'Desk lamp', price: 349, added: '2026-03-13', stock: 'Delivered' },
  { id: 2, name: 'Notebook', price: 49, added: '2026-09-01', stock: 'Shipped' },
  { id: 3, name: 'Water bottle', price: 149.5, added: null, stock: 'New' },
];

const served = table('example-server');
served.columns = columns;
served.nested = nested;
served.dataSource = queryOrders;

for (const button of document.querySelectorAll('[data-theme]')) {
  button.addEventListener('click', () => {
    products.theme = button.dataset.theme;
    for (const other of document.querySelectorAll('[data-theme]')) {
      other.setAttribute('aria-pressed', String(other === button));
    }
  });
}

const links = [...document.querySelectorAll('nav a[href^="#"]')];
const sections = links.map((link) => document.querySelector(link.getAttribute('href')));
const mark = () => {
  // The last section whose top has passed the upper part of the window.
  const passed = sections.findLastIndex((section) => section.getBoundingClientRect().top < 120);
  const atEnd = window.innerHeight + window.scrollY >= document.body.scrollHeight - 2;
  const current = atEnd ? sections.length - 1 : Math.max(passed, 0);
  links.forEach((link, index) => {
    if (index === current) link.setAttribute('aria-current', 'true');
    else link.removeAttribute('aria-current');
  });
};
window.addEventListener('scroll', mark, { passive: true });
mark();
