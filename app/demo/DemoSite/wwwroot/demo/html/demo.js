import { columns, fetchAllOrders, fetchOrdersPage, nested } from '../orders.js';

const table = document.querySelector('data-table');
table.columns = columns;
table.nested = nested;

if (new URLSearchParams(location.search).get('source') === 'server') {
  table.dataSource = fetchOrdersPage;
} else {
  const load = async () => {
    table.error = false;
    table.loading = true;
    try {
      table.rows = await fetchAllOrders();
    } catch {
      table.error = true;
    }
    table.loading = false;
  };
  table.addEventListener('retry', load);
  load();
}
