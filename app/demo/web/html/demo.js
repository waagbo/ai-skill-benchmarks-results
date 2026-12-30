import { columns, fetchOrders, fetchPage, nested } from '/shared/orders.js';

const table = document.querySelector('data-table');
table.columns = columns;
table.nested = nested;

if (new URLSearchParams(location.search).get('source') === 'server') {
  table.source = fetchPage;
} else {
  // The table gets all orders and does the rest itself.
  const load = async () => {
    table.error = false;
    table.loading = true;
    try {
      table.rows = await fetchOrders();
    } catch {
      table.error = true;
    }
    table.loading = false;
  };
  table.addEventListener('retry', load);
  load();
}
