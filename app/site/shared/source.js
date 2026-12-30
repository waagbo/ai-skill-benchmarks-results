// Where the demos get the orders: all of them as one file, or a page at a time from the server.

export const fromServer = () => new URLSearchParams(location.search).get('source') === 'server';

async function json(response) {
  if (!response.ok) throw new Error(`The server answered ${response.status}`);
  return response.json();
}

/** The data source of the table with ?source=server. */
export async function queryOrders(query, { signal }) {
  return json(
    await fetch('/api/orders/query', {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify(query),
      signal,
    }),
  );
}

export async function fetchOrders() {
  return json(await fetch('/orders.json'));
}
