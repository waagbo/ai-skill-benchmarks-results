// The script between the Blazor component and the element, with a stand-in for the component.
import { fileURLToPath } from 'node:url';
import { expect, test } from '@playwright/test';
import { main, open, ORIGIN, sortBy } from './fixture.ts';

test('tells the component what the user does, loads and cancels through it, and lets go', async ({ page }) => {
  await open(page);
  await page.route(`${ORIGIN}/data-table.blazor.js`, route =>
    route.fulfill({ path: fileURLToPath(new URL('../../blazor/DataTable.Blazor/wwwroot/data-table.blazor.js', import.meta.url)), contentType: 'text/javascript' }),
  );
  await page.evaluate(async () => {
    const w = window as any;
    const script = await import(`${location.origin}/data-table.blazor.js`);
    const table = document.createElement('data-table') as any;
    document.body.append(table);
    w.calls = [];
    w.answers = [];
    script.connect(table, {
      invokeMethodAsync: (name: string, ...args: unknown[]) => {
        w.calls.push([name, ...args]);
        return name === 'Load' ? new Promise(resolve => w.answers.push(resolve)) : Promise.resolve();
      },
    });
    // Nulls are what .NET sends for a parameter that is not set.
    script.set(table, { columns: [{ field: 'id', header: 'Id', type: 'text', decimals: null }], nested: null, locale: null, load: true, pageSize: 'all' });
    w.script = script;
    w.table = table;
  });
  const calls = () => page.evaluate(() => (window as any).calls);
  const view = { search: '', filters: {}, sort: [], page: 1, pageSize: 'all' };
  await expect.poll(calls).toEqual([['Load', 1, view]]);

  await sortBy(page, 'id');
  const sorted = { ...view, sort: [{ field: 'id', direction: 'asc' }] };
  await expect.poll(calls).toEqual([['Load', 1, view], ['Cancel', 1], ['Load', 2, sorted], ['ViewChanged', sorted]]);
  await page.evaluate(() => (window as any).answers[1]({ rows: [{ id: 'A' }], total: 1 }));
  await expect(main(page)).toHaveText(['A']);
  expect(await page.evaluate(() => (window as any).script.view((window as any).table))).toEqual(sorted);

  await page.evaluate(() => (window as any).script.disconnect((window as any).table));
  await sortBy(page, 'id');
  expect((await calls()).filter((c: unknown[]) => c[0] === 'ViewChanged')).toHaveLength(1);
});
