// Many queries, answered by the browser's engine and by the server. The browser does the
// comparing, so its own collation is the one that is tested.
import { expect, test } from '@playwright/test';

test('the server gives the same rows in the same order as the browser', async ({ page }) => {
  await page.goto('/demo/html?source=server');

  const report = await page.evaluate(async () => {
    const [{ queryRows }, { columns }] = await Promise.all([import('/data-table.js' as string), import('/demo/orders.js' as string)]);
    const orders: any[] = await (await fetch('/data/orders.json')).json();

    let seed = 7;
    const random = () => (seed = (seed * 48271) % 2147483647) / 2147483647;
    const pick = <T>(list: T[]): T => list[Math.floor(random() * list.length)]!;
    const maybe = (chance: number) => random() < chance;
    const day = () => new Date(Date.UTC(2026, 0, 1 + Math.floor(random() * 360))).toISOString().slice(0, 10);
    const amount = () => Math.floor(random() * 60000) + (maybe(0.3) ? 0.5 : 0);
    const searches = ['', 'berg', 'BERG', 'ö', 'Å', 'ø', 'jó', 'de v', ' ', 'ord-001', '<b>', '&', 'land', 'zzz', 'ä', 'aa'];

    const filterMakers = [
      () => ({ type: 'text', field: pick(['id', 'customer', 'country']), value: pick(searches.filter(Boolean)) }),
      () => ({ type: 'choices', field: 'status', values: ['New', 'Packed', 'Shipped', 'Delivered', 'Returned'].filter(() => maybe(0.5)) }),
      () => ({ type: 'number', field: 'total', from: maybe(0.7) ? amount() : null, to: maybe(0.7) ? amount() : null }),
      () => ({ type: 'date', field: pick(['ordered', 'delivered']), from: maybe(0.7) ? day() : null, to: maybe(0.7) ? day() : null }),
    ];

    const queries: any[] = [];
    // Every column in both directions, over all rows.
    for (const column of columns) {
      for (const direction of ['asc', 'desc']) {
        queries.push({ search: '', filters: [], sort: { field: column.field, direction }, page: 1, pageSize: null });
      }
    }
    for (let i = 0; i < 250; i++) {
      queries.push({
        search: maybe(0.5) ? pick(searches) : '',
        filters: filterMakers.filter(() => maybe(0.25)).map((make) => make()),
        sort: maybe(0.7) ? { field: pick(columns as any[]).field, direction: pick(['asc', 'desc']) } : null,
        page: pick([1, 1, 1, 2, 3, 40, 1000]),
        pageSize: pick([10, 25, 50, 100, null]),
      });
    }

    const different: string[] = [];
    let nonEmpty = 0;
    for (const query of queries) {
      const expected = queryRows(orders, columns, query);
      const response = await fetch('/api/orders', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(query),
      });
      const actual = await response.json();
      if (expected.rows.length > 0) nonEmpty++;
      const ids = (result: any) => `${result.total}:${result.rows.map((order: any) => order.id).join()}`;
      if (ids(expected) !== ids(actual)) different.push(JSON.stringify(query));
    }
    return { count: queries.length, nonEmpty, different };
  });

  expect(report.different).toEqual([]);
  expect(report.nonEmpty).toBeGreaterThan(report.count / 2);
});
