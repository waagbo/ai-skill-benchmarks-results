// Above the table: the search field, the active filters and "Clear all".
import { h } from './dom.ts';
import { isActive } from './query.ts';
import type { Column, View } from './types.ts';
import { filterLabel, MAX_TEXT } from './view.ts';

export interface ToolbarActions {
  search(text: string): void;
  remove(field: string): void;
  clear(): void;
}

export class Toolbar {
  readonly element: HTMLElement;
  readonly #search: HTMLInputElement;
  readonly #chips = h('div', { class: 'chips', role: 'group', 'aria-label': 'Active filters' });
  readonly #clear = h('button', { type: 'button', class: 'clear', 'data-testid': 'filter-clear' }, 'Clear all');
  readonly #actions: ToolbarActions;
  #drawn = '';

  constructor(actions: ToolbarActions) {
    this.#actions = actions;
    this.#search = h('input', { type: 'search', class: 'search', 'data-testid': 'search', placeholder: 'Search', 'aria-label': 'Search', maxlength: MAX_TEXT, autocomplete: 'off' });
    this.#search.addEventListener('input', () => actions.search(this.#search.value));
    this.#clear.addEventListener('click', () => {
      actions.clear();
      this.#search.focus();
    });
    this.element = h('div', { class: 'toolbar' }, this.#search, this.#chips, this.#clear);
  }

  /** Returns the columns that have an active filter. */
  update(view: View, columns: Column[], locale: string | undefined): Set<string> {
    if (this.#search.value !== view.search) this.#search.value = view.search;
    const active = columns.filter(c => isActive(view.filters[c.field], c));
    const labels = active.map(c => [c, filterLabel(c, view.filters[c.field]!, locale)] as const);
    const drawn = JSON.stringify(labels.map(([c, label]) => [c.field, label]));
    if (drawn !== this.#drawn) {
      this.#drawn = drawn;
      this.#chips.replaceChildren(...labels.map(([c, label]) => this.#chip(c, label)));
    }
    this.#chips.hidden = !active.length;
    this.#clear.hidden = !active.length && !view.search;
    return new Set(active.map(c => c.field));
  }

  #chip(column: Column, label: string): HTMLElement {
    const remove = h('button', { type: 'button', 'aria-label': `Remove filter ${column.header}` }, '×');
    const chip = h('div', { class: 'chip' }, h('span', {}, label), remove);
    remove.addEventListener('click', () => {
      const place = [...this.#chips.children].indexOf(chip);
      this.#actions.remove(column.field);
      // The button is gone now: go to the filter that took its place, or to the search.
      const buttons = this.#chips.querySelectorAll('button');
      (buttons[Math.min(place, buttons.length - 1)] ?? this.#search).focus();
    });
    return chip;
  }
}
