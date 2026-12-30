// The live examples of the documentation.
import { columns, nested } from './demo/shared/columns.js';
import { fetchOrders, loadOrders } from './demo/shared/orders.js';

const example = id => document.querySelector(`#${id} data-table`);

const products = example('columns');
products.columns = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
];
products.rows = [
  { name: 'Desk lamp', price: 349 },
  { name: 'Notebook', price: 49 },
];

const server = example('rows-from-a-server');
server.columns = columns;
server.nested = nested;
server.pageSize = 10;
server.loadRows = loadOrders;

// The other three share the orders, fetched once.
const themed = example('colours-and-theme');
const tables = [example('live-example'), example('nested-tables'), themed];
for (const table of tables) {
  table.columns = columns;
  table.nested = nested;
  table.addEventListener('retry', load);
}

async function load() {
  for (const table of tables) Object.assign(table, { error: false, loading: true });
  try {
    const orders = await fetchOrders();
    const [live, withShipments, coloured] = tables;
    live.rows = orders;
    withShipments.rows = orders.slice(0, 8);
    coloured.rows = orders.slice(0, 5);
  } catch {
    for (const table of tables) table.error = true;
  } finally {
    for (const table of tables) table.loading = false;
  }
}
load();

const buttons = document.querySelectorAll('[data-theme]');
function choose(theme) {
  themed.theme = theme || undefined;
  for (const button of buttons) button.setAttribute('aria-pressed', String(button.dataset.theme === theme));
}
for (const button of buttons) button.addEventListener('click', () => choose(button.dataset.theme));
choose('');
