// The orders in plain HTML: set the columns, then give the table rows or a way to load them.
import { columns, nested } from './shared/columns.js';
import { fetchOrders, fromServer, loadOrders } from './shared/orders.js';

const table = document.querySelector('data-table');
table.columns = columns;
table.nested = nested;

async function load() {
  table.error = false;
  table.loading = true;
  try {
    table.rows = await fetchOrders();
  } catch {
    table.error = true;
  } finally {
    table.loading = false;
  }
}

if (fromServer()) {
  table.loadRows = loadOrders;
} else {
  table.addEventListener('retry', load);
  load();
}
