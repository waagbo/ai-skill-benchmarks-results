/**
 * The limits of TASK.md for 10,000 rows in the browser. Each time runs from the user's
 * action to the first frame with the new rows. The processor runs at half speed, to be
 * no faster than an ordinary laptop.
 */
import { expect, test, type Page } from '@playwright/test';
import { demos, open } from './table.ts';

const SLOWDOWN = 2;

/** Times an action in the page. Returns the time and the ids of the rows after it. */
function measure(page: Page, action: string, value = ''): Promise<{ time: number; first: string }> {
  return page.evaluate(
    async ([action, value]) => {
      const root = document.querySelector('data-table')!.shadowRoot!;
      const find = <T extends Element>(selector: string) => root.querySelector<T>(selector)!;
      const set = (selector: string, text: string, type = 'input') => {
        const field = find<HTMLInputElement>(selector);
        field.value = text;
        field.dispatchEvent(new Event(type, { bubbles: true }));
      };
      const start = performance.now();
      if (action === 'sort') find<HTMLElement>(`[data-field="${value}"] [data-testid="sort-button"]`).click();
      if (action === 'search') set('[data-testid="search"]', value!);
      if (action === 'option') find<HTMLElement>(`[data-testid="filter-option"][data-value="${value}"]`).click();
      if (action === 'from') set('[data-testid="filter-from"]', value!);
      if (action === 'page-size') set('[data-testid="page-size"]', value!, 'change');
      await new Promise((done) => requestAnimationFrame(() => setTimeout(done)));
      const time = performance.now() - start;
      return { time, first: find('[data-testid="row"]').getAttribute('data-row-id')! };
    },
    [action, value],
  );
}

/** Jumps to places all over the list, and times how long until the rows there are drawn. */
function jump(page: Page): Promise<number> {
  return page.evaluate(async () => {
    const root = document.querySelector('data-table')!.shadowRoot!;
    const scroller = root.querySelector<HTMLElement>('.scroll')!;
    let slowest = 0;
    for (const at of [0.5, 0.05, 0.93, 0.31, 1, 0, 0.77, 0.12]) {
      const start = performance.now();
      scroller.scrollTop = (scroller.scrollHeight - scroller.clientHeight) * at;
      const box = scroller.getBoundingClientRect();
      const rowAt = (y: number) => root.elementFromPoint(box.left + 60, y)?.closest('[data-testid="row"], .detail');
      // A row below the headings and one at the bottom edge.
      while (!rowAt(box.top + 60) || !rowAt(box.bottom - 8)) {
        await new Promise((done) => requestAnimationFrame(done));
        if (performance.now() - start > 2000) throw new Error(`No rows at ${at}`);
      }
      await new Promise((done) => requestAnimationFrame(() => setTimeout(done)));
      slowest = Math.max(slowest, performance.now() - start);
    }
    return slowest;
  });
}

for (const demo of demos) {
  test(`${demo}: 10,000 rows stay within the limits`, async ({ page }) => {
    test.setTimeout(90_000);
    await open(page, demo, 'browser');
    const session = await page.context().newCDPSession(page);
    await session.send('Emulation.setCPUThrottlingRate', { rate: SLOWDOWN });

    const times: Record<string, number> = {};
    let shown = '';
    const step = async (name: string, limit: number, action: string, value: string) => {
      const { time, first } = await measure(page, action, value);
      expect(first, `${name} changes the first row`).not.toBe(shown);
      shown = first;
      times[name] = Math.round(time);
      expect.soft(time, name).toBeLessThan(limit);
    };
    const filter = (field: string) =>
      page.locator(`[data-field="${field}"][data-level="0"] [data-testid="filter-button"]`).click();

    for (const size of ['25', 'all']) {
      if (size === 'all') {
        await page.getByTestId('filter-clear').click();
        const { time } = await measure(page, 'page-size', 'all');
        times['change to all'] = Math.round(time);
        expect.soft(time, 'change to all rows').toBeLessThan(500);
        shown = 'ORD-00001';
      }
      await step(`${size}: sort by customer`, 300, 'sort', 'customer');
      await step(`${size}: sort by total`, 300, 'sort', 'total');
      await step(`${size}: search`, 300, 'search', 'berg');
      await filter('status');
      await step(`${size}: filter by status`, 300, 'option', 'Delivered');
      await filter('total');
      await step(`${size}: filter by total`, 300, 'from', '5000');
      await page.keyboard.press('Escape');
    }

    await page.getByTestId('filter-clear').click();
    await page.locator('[data-testid="row"][data-row-id] [data-testid="open-button"]').first().click();
    times['slowest jump'] = Math.round(await jump(page));
    expect.soft(times['slowest jump'], 'jump while scrolling').toBeLessThan(200);

    console.log(`${demo}: ${JSON.stringify(times)}`);
  });
}
