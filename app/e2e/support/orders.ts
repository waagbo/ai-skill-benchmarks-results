import { readFileSync } from 'node:fs';

export interface Order {
  id: string;
  customer: string;
  country: string;
  status: string;
  ordered: string;
  delivered: string | null;
  total: number;
  shipments: {
    id: string;
    carrier: string;
    sent: string;
    weight: number;
    items: { id: string; product: string; quantity: number; price: number }[];
  }[];
}

/** The orders the demos show. The build writes the file. */
export const readOrders = (): Order[] =>
  JSON.parse(readFileSync(new URL('../../data/orders.json', import.meta.url), 'utf8')) as Order[];
