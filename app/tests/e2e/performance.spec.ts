// The limits of TASK.md with all 10,000 rows in the browser, on a slowed down processor.
import { expect, test } from '@playwright/test';
import { DEMOS, open } from './helpers.ts';

/** How much slower than this machine. Set PERF_THROTTLE=1 to measure without. */
const THROTTLE = Number(process.env['PERF_THROTTLE'] ?? 4);

for (const demo of DEMOS) {
  test(`${demo}: rows are there fast enough`, async ({ page }) => {
    await open(page, demo, 'browser');
    const session = await page.context().newCDPSession(page);
    await session.send('Emulation.setCPUThrottlingRate', { rate: THROTTLE });

    // Each action runs in the page and is timed until the frame with its result has been painted.
    const times = await page.evaluate(async () => {
      const table = document.querySelector('data-table')!;
      const root = table.shadowRoot!;
      const $ = <T extends Element = HTMLElement>(selector: string) => root.querySelector<T>(selector)!;
      const painted = () => new Promise<void>((resolve) => requestAnimationFrame(() => setTimeout(resolve)));
      const results: { name: string; limit: number; ms: number; shown: string }[] = [];
      const time = async (name: string, limit: number, action: () => void) => {
        await painted();
        const start = performance.now();
        action();
        await painted();
        results.push({
          name,
          limit,
          ms: Math.round(performance.now() - start),
          shown: `${$('[data-testid=page-info]').textContent} / ${$('tr.row')?.getAttribute('data-row-id') ?? 'no rows'}`,
        });
      };
      const type = (selector: string, value: string) => {
        const input = $<HTMLInputElement>(selector);
        input.value = value;
        input.dispatchEvent(new Event('input', { bubbles: true }));
      };
      const sort = (field: string) => $(`th[data-field="${field}"] [data-testid=sort-button]`).click();
      const filter = (field: string) => $(`th[data-field="${field}"] [data-testid=filter-button]`).click();
      const pageSize = (value: string) => {
        const select = $<HTMLSelectElement>('[data-testid=page-size]');
        select.value = value;
        select.dispatchEvent(new Event('change', { bubbles: true }));
      };
      const actions = async (rows: string) => {
        for (const field of ['customer', 'id', 'country', 'status', 'ordered', 'delivered', 'total']) {
          await time(`sort ${field} ascending, ${rows}`, 300, () => sort(field));
          await time(`sort ${field} descending, ${rows}`, 300, () => sort(field));
        }
        await time(`search one letter, ${rows}`, 300, () => type('[data-testid=search]', 'e'));
        await time(`search, ${rows}`, 300, () => type('[data-testid=search]', 'berg'));
        await time(`clear the search, ${rows}`, 300, () => type('[data-testid=search]', ''));
        filter('customer');
        await time(`text filter, ${rows}`, 300, () => type('[data-testid=filter-text]', 'a'));
        await time(`clear text filter, ${rows}`, 300, () => type('[data-testid=filter-text]', ''));
        filter('status');
        await time(`choice filter, ${rows}`, 300, () => $('[data-value=Shipped]').click());
        filter('total');
        await time(`number filter, ${rows}`, 300, () => type('[data-testid=filter-from]', '100'));
        filter('ordered');
        await time(`date filter, ${rows}`, 300, () => type('[data-testid=filter-to]', '2026-11-30'));
        await time(`clear all, ${rows}`, 300, () => $('[data-testid=filter-clear]').click());
      };

      await actions('25 rows per page');
      await time('change to all rows', 500, () => pageSize('all'));
      await actions('all rows');
      await time('change to all rows again', 500, () => (pageSize('25'), pageSize('all')));

      const viewport = $<HTMLElement>('.viewport');
      for (const [index, fraction] of [0.5, 1, 0.13, 0.87, 0.01, 0.66, 0].entries()) {
        await time(`jump ${index + 1} while scrolling`, 200, () => {
          viewport.scrollTop = fraction * (viewport.scrollHeight - viewport.clientHeight);
        });
        // A row has to be in the middle of the view, not an empty space.
        const box = viewport.getBoundingClientRect();
        const middle = root.elementFromPoint(box.x + 100, box.y + box.height / 2)?.closest('tr.row');
        results.at(-1)!.shown = middle ? middle.getAttribute('data-row-id')! : 'no rows';
      }
      return results;
    });

    const worst = (limit: number) => Math.max(...times.filter((t) => t.limit === limit).map((t) => t.ms));
    console.log(`${demo} at 1/${THROTTLE} speed, slowest: ${worst(300)} ms after a change (limit 300), ` +
      `${worst(500)} ms to all rows (limit 500), ${worst(200)} ms after a jump (limit 200)`);
    for (const { name, limit, ms, shown } of times) {
      expect.soft(ms, `${name}: ${shown}`).toBeLessThanOrEqual(limit);
      expect.soft(shown, name).not.toContain('no rows');
    }
  });
}
