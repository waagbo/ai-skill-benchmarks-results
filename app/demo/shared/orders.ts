// How the JavaScript demos get the orders: all at once, or a page at a time from the server.
import type { LoadRows } from '../../packages/data-table/src/types.ts';

export const fromServer = () => new URLSearchParams(location.search).get('source') === 'server';

export async function fetchOrders(): Promise<object[]> {
  // The same 10 seconds that the table gives a server page.
  const response = await fetch('/api/orders', { signal: AbortSignal.timeout(10_000) });
  if (!response.ok) throw new Error(`The orders could not be fetched: ${response.status}`);
  return (await response.json()) as object[];
}

export const loadOrders: LoadRows = async (view, { signal }) => {
  const response = await fetch('/api/orders/query', {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify(view),
    signal,
  });
  if (!response.ok) throw new Error(`The page could not be fetched: ${response.status}`);
  return (await response.json()) as { rows: object[]; total: number };
};
