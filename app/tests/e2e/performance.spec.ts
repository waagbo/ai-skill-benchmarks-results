// The four limits of TASK.md, with all 10,000 orders in the browser. Each is measured in the
// page, from the action to the frame in which the new rows are on screen, after any delay.
import { expect, test, type Page } from '@playwright/test';
import { allOrders, mount } from './fixture.ts';

/** Runs an action in the page and returns the milliseconds until `done` holds and is painted. */
async function timed(page: Page, action: string, done: string): Promise<number> {
  // CPU_SLOWDOWN=4 runs the page on a quarter of the processor, to see how much room is left.
  if (process.env.CPU_SLOWDOWN) {
    const session = await page.context().newCDPSession(page);
    await session.send('Emulation.setCPUThrottlingRate', { rate: Number(process.env.CPU_SLOWDOWN) });
  }
  const ms = await page.evaluate(
    ([action, done]) =>
      new Promise<number>(resolve => {
        const root = document.querySelector('data-table')!.shadowRoot!;
        const $ = (selector: string) => root.querySelector<HTMLElement>(selector)!;
        const $$ = (selector: string) => [...root.querySelectorAll<HTMLElement>(selector)];
        const run = new Function('$', '$$', `return ${action}`);
        const check = new Function('$', '$$', `return ${done}`);
        const start = performance.now();
        run($, $$);
        const look = () => {
          // A frame has been painted once the task after its animation frame runs.
          if (check($, $$)) requestAnimationFrame(() => setTimeout(() => resolve(performance.now() - start)));
          else requestAnimationFrame(look);
        };
        look();
      }),
    [action, done] as const,
  );
  if (process.env.PERF_LOG) console.log(`${Math.round(ms)} ms: ${action.slice(0, 90)}`);
  return ms;
}

const SEARCH = (text: string) => `((i => { i.value = '${text}'; i.dispatchEvent(new Event('input')) })($('[data-testid="search"]')))`;
const SORT = (field: string) => `$('[data-testid="header"][data-field="${field}"] [data-testid="sort-button"]').click()`;
const FILTER = `(($('[data-testid="header"][data-field="customer"] [data-testid="filter-button"]').click()), (i => { i.value = 'sport'; i.dispatchEvent(new Event('input')) })($('[data-testid="filter-text"]')))`;
const TOTAL = (n: string) => `$('[data-testid="page-info"]').dataset.total === '${n}'`;
const FIRST = `$('[data-testid="row"]')`;

for (const pageSize of [25, 'all'] as const) {
  test.describe(`with ${pageSize} rows per page`, () => {
    test.beforeEach(async ({ page }) => {
      await mount(page, { rows: allOrders, view: { pageSize }, css: 'data-table { height: 700px; max-height: none; }' });
      await expect(page.getByTestId('page-info')).toHaveAttribute('data-total', '10000');
    });

    test('new rows are visible within 300 ms of sorting', async ({ page }) => {
      for (const field of ['customer', 'total', 'delivered']) {
        const ms = await timed(page, SORT(field), `$('[data-testid="header"][data-field="${field}"]').getAttribute('aria-sort') === 'ascending' && ${FIRST}`);
        expect(ms, field).toBeLessThanOrEqual(300);
      }
    });

    test('new rows are visible within 300 ms of typing a search', async ({ page }) => {
      expect(await timed(page, SEARCH('lamp'), TOTAL('2319'))).toBeLessThanOrEqual(300);
      expect(await timed(page, SEARCH(''), TOTAL('10000'))).toBeLessThanOrEqual(300);
    });

    test('new rows are visible within 300 ms of filtering', async ({ page }) => {
      const sports = allOrders.filter((o: any) => o.customer.includes('Sport')).length;
      expect(await timed(page, FILTER, TOTAL(String(sports)))).toBeLessThanOrEqual(300);
    });
  });
}

test('changing to all 10,000 rows on one page takes at most 500 ms', async ({ page }) => {
  await mount(page, { rows: allOrders });
  await expect(page.getByTestId('page-info')).toHaveAttribute('data-total', '10000');
  const all = `((s => { s.value = 'all'; s.dispatchEvent(new Event('change')) })($('[data-testid="page-size"]')))`;
  const ms = await timed(page, all, `$('[data-testid="page-info"]').textContent === '1–10,000 of 10,000' && ${FIRST}`);
  expect(ms).toBeLessThanOrEqual(500);
});

test('rows are visible within 200 ms of jumping to any position', async ({ page }) => {
  await mount(page, { rows: allOrders, view: { pageSize: 'all' }, css: 'data-table { height: 700px; max-height: none; }' });
  await expect(page.getByTestId('page-info')).toHaveAttribute('data-total', '10000');
  // Some rows open, so that rows do not all take the same height.
  for (const id of ['ORD-00002', 'ORD-00004']) await page.locator(`[data-row-id="${id}"] [data-testid="open-button"]`).click();
  // What is on screen halfway down the view must be a row, not a spacer.
  const covered = `(box => $('.scroller').getRootNode().elementFromPoint(box.x + 100, box.y + box.height / 2)?.closest('tr[data-testid="row"]'))($('.scroller').getBoundingClientRect())`;
  for (const share of [0.5, 0.9, 0.13, 1, 0, 0.77, 0.02]) {
    const jump = `(s => { s.scrollTop = (s.scrollHeight - s.clientHeight) * ${share} })($('.scroller'))`;
    expect(await timed(page, jump, covered), String(share)).toBeLessThanOrEqual(200);
  }
});
