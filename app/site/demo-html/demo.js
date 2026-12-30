import '/data-table.js';
import { columns, nested } from '/shared/orders.js';
import { fetchOrders, fromServer, queryOrders } from '/shared/source.js';

const table = document.querySelector('data-table');
table.columns = columns;
table.nested = nested;

if (fromServer()) {
  // The table asks for what it needs, and handles loading, errors and trying again itself.
  table.dataSource = queryOrders;
} else {
  const load = async () => {
    table.loading = true;
    table.error = false;
    try {
      table.rows = await fetchOrders();
    } catch {
      table.error = true;
    }
    table.loading = false;
  };
  table.addEventListener('data-table-retry', load);
  await load();
}
