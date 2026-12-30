/** The popup with the filter of one column. */
import { element } from './dom.js';
import type { Column, Filter, StatusOption } from './types.js';

export class FilterPanel {
  readonly column: Column;
  readonly button: HTMLButtonElement;
  readonly node: HTMLDivElement;
  readonly #listeners = new AbortController();

  constructor(
    column: Column,
    button: HTMLButtonElement,
    filter: Filter | undefined,
    options: readonly StatusOption[],
    /** `typed` is `true` when the user is in the middle of writing. */
    change: (filter: Filter, typed: boolean) => void,
    close: (refocus: boolean) => void,
  ) {
    this.column = column;
    this.button = button;
    this.node = element(
      'div',
      // It takes the focus itself on a click beside its fields, so that nothing outside gets it.
      { class: 'panel', part: 'filter-panel', role: 'dialog', tabindex: -1, popover: 'manual', 'aria-label': `Filter ${column.header}`, 'data-testid': 'filter-panel' },
      element('p', { class: 'panel-title', 'aria-hidden': 'true' }, column.header),
    );

    switch (column.type) {
      case 'status':
        this.#choices(options, filter, change);
        break;
      case 'number':
      case 'date':
        this.#range(column.type, filter, change);
        break;
      default:
        this.#text(filter, change);
    }

    const { signal } = this.#listeners;
    // Escape closes, wherever the focus is.
    document.addEventListener(
      'keydown',
      event => {
        if (event.key !== 'Escape' || event.defaultPrevented) return;
        event.preventDefault();
        event.stopPropagation();
        close(true);
      },
      { signal, capture: true },
    );
    document.addEventListener(
      'pointerdown',
      event => {
        const path = event.composedPath();
        if (!path.includes(this.node) && !path.includes(this.button)) close(false);
      },
      { signal, capture: true },
    );
    // Tabbing out of either end goes back to the button that opened the panel. Invisible stops
    // catch it, because Tab also steps through the parts inside a date field.
    const stop = () => {
      const node = element('span', { class: 'sr-only', tabindex: 0 });
      node.addEventListener('focus', () => close(true));
      return node;
    };
    this.node.prepend(stop());
    this.node.append(stop());
    this.node.addEventListener(
      'focusout',
      event => {
        const next = event.relatedTarget as Node | null;
        if (next && next !== this.button && !this.node.contains(next)) close(false);
      },
      { signal },
    );
    window.addEventListener('resize', () => this.position(), { signal });
    document.addEventListener('scroll', () => this.position(), { signal, capture: true, passive: true });
  }

  #text(filter: Filter | undefined, change: (filter: Filter, typed: boolean) => void): void {
    const input = element('input', {
      type: 'text',
      'data-testid': 'filter-text',
      'aria-label': `${this.column.header} contains`,
      autocomplete: 'off',
      spellcheck: 'false',
    });
    input.value = filter?.type === 'text' ? filter.value : '';
    input.addEventListener('input', () => change({ type: 'text', value: input.value }, true));
    this.node.append(input);
  }

  #choices(options: readonly StatusOption[], filter: Filter | undefined, change: (filter: Filter, typed: boolean) => void): void {
    const chosen = new Set(filter?.type === 'status' ? filter.values : []);
    const list = element('div', { class: 'choices', role: 'group', 'aria-label': this.column.header });
    for (const option of options) {
      const input = element('input', { type: 'checkbox', 'data-testid': 'filter-option', 'data-value': option.value });
      input.checked = chosen.has(option.value);
      input.addEventListener('change', () => {
        const values = [...list.querySelectorAll('input')].filter(box => box.checked).map(box => box.dataset['value']!);
        change({ type: 'status', values }, false);
      });
      list.append(element('label', {}, input, element('span', {}, option.label ?? option.value)));
    }
    this.node.append(list);
  }

  #range(type: 'number' | 'date', filter: Filter | undefined, change: (filter: Filter, typed: boolean) => void): void {
    const field = (end: 'from' | 'to') => {
      const input = element('input', { type, 'data-testid': `filter-${end}`, step: type === 'number' ? 'any' : null });
      const value = filter?.type === type ? filter[end] : null;
      input.value = value == null ? '' : String(value);
      return input;
    };
    const from = field('from');
    const to = field('to');
    const emit = () => {
      if (type === 'number') {
        const number = (input: HTMLInputElement) => (Number.isFinite(input.valueAsNumber) ? input.valueAsNumber : null);
        change({ type, from: number(from), to: number(to) }, true);
      } else {
        // While a year is being typed the field reports years such as 0002: wait for the whole year.
        const date = (input: HTMLInputElement) => (/^[1-9]\d{3}-/.test(input.value) ? input.value : null);
        change({ type, from: date(from), to: date(to) }, true);
      }
    };
    from.addEventListener('input', emit);
    to.addEventListener('input', emit);
    this.node.append(
      element(
        'div',
        { class: 'range' },
        element('label', {}, element('span', {}, 'From'), from),
        element('label', {}, element('span', {}, 'To'), to),
      ),
    );
  }

  open(): void {
    this.node.showPopover();
    this.position();
    this.node.querySelector('input')?.focus({ preventScroll: true });
  }

  /** Below the button, or above it when there is more room there; scrolls when neither is enough. */
  position(): void {
    const button = this.button.getBoundingClientRect();
    const viewport = document.documentElement.clientWidth;
    const left = Math.max(8, Math.min(button.left - 16, viewport - this.node.offsetWidth - 8));
    // The height of the content, also while the panel is held smaller than that.
    const height = this.node.scrollHeight + 2;
    const below = window.innerHeight - button.bottom - 14;
    const above = button.top - 14;
    const up = height > below && above > below;
    const room = Math.max(96, up ? above : below);
    this.node.style.maxHeight = `${room}px`;
    this.node.style.left = `${left}px`;
    this.node.style.top = `${up ? button.top - 6 - Math.min(height, room) : button.bottom + 6}px`;
  }

  destroy(): void {
    this.#listeners.abort();
    this.node.remove();
  }
}
