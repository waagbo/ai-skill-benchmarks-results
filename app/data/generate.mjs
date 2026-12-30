// Writes orders.json next to this file: 10,000 orders with their shipments and items.
// The result is the same on every machine:  node data/generate.mjs
import { writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const NAMES = ['Nordby', 'Åsgård', 'de Vries', 'Östberg', 'Keller', 'Lindqvist', 'Kowalska', 'Bakker', 'Virtanen', 'Jónsdóttir', 'Møller', 'Schäfer', 'van Dijk', 'Berg', 'Zielinski', 'Aalto'];
const SHOPS = ['Sport', 'Books', 'Bikes', 'Kitchen', 'Garden', 'Toys', 'Music', 'Outdoor'];
const COUNTRIES = ['Denmark', 'Finland', 'Germany', 'Iceland', 'Netherlands', 'Norway', 'Poland', 'Sweden'];
const STATUSES = ['New', 'Packed', 'Shipped', 'Delivered', 'Returned'];
const CARRIERS = ['Posten', 'DHL', 'Bring', 'PostNord', 'UPS'];
const PRODUCTS = [['Desk lamp', 34900], ['Water bottle', 14950], ['Notebook', 4900], ['Rain jacket', 119900], ['Chef knife', 64900], ['Board game', 39900], ['Bike light', 22950], ['Headphones', 149900], ['Garden gloves', 9900], ['Backpack', 89900]];

export function orders() {
  let state = 20270104;
  const random = () => {
    state = (state + 0x6d2b79f5) | 0;
    let t = Math.imul(state ^ (state >>> 15), 1 | state);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
  const between = (low, high) => low + Math.floor(random() * (high - low + 1));
  const pick = list => list[between(0, list.length - 1)];
  const day = n => new Date(Date.UTC(2026, 0, 1 + n)).toISOString().slice(0, 10);

  return Array.from({ length: 10000 }, (_, i) => {
    const number = String(i + 1).padStart(5, '0');
    const status = pick(STATUSES);
    const ordered = between(0, 340);
    const sent = status === 'New' || status === 'Packed' ? 0 : between(1, 3);
    let cents = 0;
    const shipments = Array.from({ length: sent }, (_, s) => ({
      id: `SHP-${number}-${s + 1}`,
      carrier: pick(CARRIERS),
      sent: day(ordered + between(1, 4)),
      weight: between(2, 240) / 10,
      items: Array.from({ length: between(1, 4) }, (_, n) => {
        const [product, price] = pick(PRODUCTS);
        const quantity = between(1, 12);
        cents += price * quantity;
        return { id: `ITM-${number}-${s + 1}-${n + 1}`, product, quantity, price: price / 100 };
      }),
    }));
    return {
      id: `ORD-${number}`,
      customer: i % 250 === 6 ? 'Fish <b>&</b> Chips' : `${pick(NAMES)} ${pick(SHOPS)}`,
      country: pick(COUNTRIES),
      status,
      ordered: day(ordered),
      delivered: status === 'Delivered' || status === 'Returned' ? day(ordered + between(5, 20)) : null,
      total: (cents || between(50, 9000) * 100) / 100,
      shipments,
    };
  });
}

if (process.argv[1] === fileURLToPath(import.meta.url)) writeFileSync(new URL('orders.json', import.meta.url), JSON.stringify(orders()));
