// Where the orders of the plain HTML and React demos come from. ?source=server picks the Server source.
const parameters = new URLSearchParams(location.search);
export const serverSource = parameters.get('source') === 'server';
// For the browser tests alone: a count of the Server source's requests, and a button that calls reload().
export const testControls = parameters.has('testControls');

/** All orders, for a Browser source. */
export async function fetchOrders() {
  return read(await fetch('/api/orders'));
}

/**
 * One page of the orders, for a Server source: the table's `loadRows`.
 * @type {import('data-table-react').LoadRows}
 */
export async function fetchPage(query, signal) {
  const response = await fetch('/api/orders/query', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(query),
    signal,
  });
  return read(response);
}

/** @param {Response} response */
function read(response) {
  if (!response.ok) throw new Error(`${response.url} answered ${response.status}`);
  return response.json();
}
