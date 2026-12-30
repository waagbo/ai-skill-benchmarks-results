import type { Page } from '@playwright/test';

export type Demo = 'html' | 'react' | 'blazor';

/** Opens a demo with all orders in the browser, on a CPU half as fast as this one. */
export async function openSlowDemo(page: Page, demo: Demo): Promise<void> {
  await page.goto(`/demo/${demo}`);
  await page.getByTestId('row').first().waitFor({ timeout: 30_000 });
  const session = await page.context().newCDPSession(page);
  await session.send('Emulation.setCPUThrottlingRate', { rate: 2 });
}

export type Action =
  | { select: string; value: string }
  | { click: string; shift?: boolean }
  | { type: string; text: string }
  | { scroll: number };

/** What shows that the table has caught up: the first order in view and, if given, the text of page-info. */
export interface Shown {
  first: string;
  info?: string;
}

/**
 * Does something in the table and returns the milliseconds until it shows what is expected
 * and the browser has drawn it.
 */
export async function timeUntil(page: Page, action: Action, expected: Shown): Promise<number> {
  return page.evaluate(
    async ({ action, expected }) => {
      const root = document.querySelector('data-table')?.shadowRoot;
      if (!root) throw new Error('No table');
      const find = <T extends Element>(selector: string) => {
        const element = root.querySelector<T>(selector);
        if (!element) throw new Error(`Nothing matches ${selector}`);
        return element;
      };
      const viewport = find<HTMLElement>('.viewport');

      const firstInView = () => {
        const box = viewport.getBoundingClientRect();
        const cells = root.querySelectorAll('[data-testid="row"][data-level="0"] > [data-field="id"]');
        for (const cell of cells) {
          const { top, height } = cell.getBoundingClientRect();
          // Below the sticky headings.
          if (top + height / 2 > box.top + 40) return cell.textContent;
        }
        return undefined;
      };
      const done = () =>
        firstInView() === expected.first &&
        (expected.info === undefined || find('[data-testid="page-info"]').textContent === expected.info);
      // Otherwise the time measured would say nothing.
      if (done()) throw new Error(`Already shows ${expected.first} before the action`);

      const start = performance.now();
      if ('select' in action) {
        const select = find<HTMLSelectElement>(action.select);
        select.value = action.value;
        select.dispatchEvent(new Event('change', { bubbles: true }));
      } else if ('click' in action) {
        find(action.click).dispatchEvent(
          new MouseEvent('click', { bubbles: true, composed: true, shiftKey: action.shift ?? false }),
        );
      } else if ('type' in action) {
        const input = find<HTMLInputElement>(action.type);
        input.value = action.text;
        input.dispatchEvent(new Event('input', { bubbles: true }));
      } else {
        viewport.scrollTop = action.scroll;
      }

      await new Promise<void>((resolve, reject) => {
        const check = () => {
          if (done()) requestAnimationFrame(() => setTimeout(resolve));
          else if (performance.now() - start > 5000) reject(new Error(`Never showed ${expected.first}`));
          else requestAnimationFrame(check);
        };
        check();
      });
      return performance.now() - start;
    },
    { action, expected },
  );
}
