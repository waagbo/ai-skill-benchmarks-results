// The limits of TASK.md, with the processor slowed down to stand for a slower laptop.
import { expect, test, type Page } from '@playwright/test';
import { DEMOS, open } from './helpers';

const SLOWDOWN = 2;

/** Milliseconds from an action until the frame after it is on screen, with the number of the first row. */
function measure(page: Page, action: string): Promise<number> {
  return page.evaluate(async action => {
    const frame = () => new Promise(resolve => requestAnimationFrame(() => setTimeout(resolve)));
    const root = document.querySelector('data-table')!.shadowRoot!;
    await frame();
    const start = performance.now();
    new Function('root', action)(root);
    await frame();
    if (!root.querySelector('[data-testid=row]')) throw new Error(`No rows after ${action}`);
    return performance.now() - start;
  }, action);
}

const click = (field: string) => `root.querySelector('th[data-field=${field}] .sort').click()`;
const type = (text: string) => `const s = root.querySelector('.search'); s.value = '${text}'; s.dispatchEvent(new Event('input'))`;
const size = (value: string) => `const s = root.querySelector('select'); s.value = '${value}'; s.dispatchEvent(new Event('change'))`;

for (const demo of DEMOS) {
  test(`${demo}: stays within the limits with 10,000 rows`, async ({ page }) => {
    await open(page, demo, 'browser');
    const session = await page.context().newCDPSession(page);
    await session.send('Emulation.setCPUThrottlingRate', { rate: SLOWDOWN });
    const times: Record<string, number> = {};
    const expectWithin = async (limit: number, name: string, action: string) => {
      times[name] = Math.round(await measure(page, action));
      expect.soft(times[name], name).toBeLessThan(limit);
    };

    for (const pageSize of ['25', 'all']) {
      if (pageSize === 'all') await expectWithin(500, 'all rows on one page', size('all'));
      for (const field of ['customer', 'total', 'status', 'ordered']) await expectWithin(300, `${pageSize}: sort ${field}`, click(field));
      for (const text of ['b', 'be', 'berg', '']) await expectWithin(300, `${pageSize}: search '${text}'`, type(text));
      await expectWithin(
        300,
        `${pageSize}: filter`,
        `root.querySelector('th[data-field=customer] .filter').click(); const i = root.querySelector('[data-testid=filter-text]'); i.value = 'a'; i.dispatchEvent(new Event('input'))`,
      );
      await measure(page, `root.querySelector('[data-testid=filter-clear]').click()`);
    }

    for (const fraction of [0.5, 0.95, 0.1, 1, 0]) {
      times[`jump to ${fraction}`] = Math.round(
        await page.evaluate(async fraction => {
          const root = document.querySelector('data-table')!.shadowRoot!;
          const scroller = root.querySelector('.scroller')!;
          const start = performance.now();
          scroller.scrollTop = (scroller.scrollHeight - scroller.clientHeight) * fraction;
          // Until a row lies in the middle of the view.
          for (;;) {
            await new Promise(resolve => requestAnimationFrame(() => setTimeout(resolve)));
            const view = scroller.getBoundingClientRect();
            const middle = view.top + view.height / 2;
            const there = [...root.querySelectorAll('[data-testid=row]')].some(row => {
              const box = row.getBoundingClientRect();
              return box.top <= middle && box.bottom >= middle;
            });
            if (there) return performance.now() - start;
          }
        }, fraction),
      );
      expect.soft(times[`jump to ${fraction}`]).toBeLessThan(200);
    }
    console.log(demo, `${SLOWDOWN}x slower processor, ms:`, JSON.stringify(times));
  });
}
