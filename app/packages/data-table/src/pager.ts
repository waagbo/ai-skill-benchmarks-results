// Below the table: which rows show, how many per page, and the paging buttons.
import { h } from './dom.ts';
import { formatCount } from './format.ts';
import type { PageSize } from './types.ts';
import { PAGE_SIZES, pageInfo } from './view.ts';

export interface PagerActions {
  page(page: number): void;
  pageSize(size: PageSize): void;
}

const BUTTONS = [
  ['first', '«', 'First page'],
  ['previous', '‹', 'Previous page'],
  ['next', '›', 'Next page'],
  ['last', '»', 'Last page'],
] as const;

export class Pager {
  readonly element: HTMLElement;
  readonly #info = h('div', { 'data-testid': 'page-info' });
  readonly #size = h('select', { 'data-testid': 'page-size' }, ...PAGE_SIZES.map(s => h('option', { value: s }, s === 'all' ? 'All' : String(s))));
  readonly #buttons: HTMLButtonElement[];
  #targets = [1, 1, 1, 1];

  constructor(actions: PagerActions) {
    this.#size.addEventListener('change', () => actions.pageSize(this.#size.value === 'all' ? 'all' : (Number(this.#size.value) as PageSize)));
    this.#buttons = BUTTONS.map(([name, sign, label], i) => {
      const button = h('button', { type: 'button', 'data-testid': `page-${name}`, 'aria-label': label }, sign);
      button.addEventListener('click', () => {
        actions.page(this.#targets[i]!);
        // A button that now leads nowhere loses the focus: hand it to the one that leads back.
        if (button.disabled) this.#buttons[i < 2 ? 2 : 1]!.focus();
      });
      return button;
    });
    const pager = h('div', { class: 'pager' }, h('label', {}, 'Rows per page', this.#size), ...this.#buttons);
    this.element = h('div', { class: 'footer' }, this.#info, pager);
  }

  /** `total` is undefined while it is not known how many rows match. */
  update(total: number | undefined, page: number, pageSize: PageSize, locale: string | undefined): void {
    this.#size.value = String(pageSize);
    const info = pageInfo(total ?? 0, page, pageSize);
    const count = (n: number) => formatCount(n, locale);
    if (total === undefined) {
      this.#info.textContent = '';
      delete this.#info.dataset.total;
    } else {
      this.#info.textContent = `${count(total ? info.start + 1 : 0)}–${count(info.end)} of ${count(total)}`;
      this.#info.dataset.total = String(total);
    }
    this.#targets = [1, info.page - 1, info.page + 1, info.last];
    this.#buttons.forEach((button, i) => (button.disabled = total === undefined || (i < 2 ? info.page <= 1 : info.page >= info.last)));
  }
}
