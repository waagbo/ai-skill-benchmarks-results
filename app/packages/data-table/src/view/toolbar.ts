/** The search field and the active filters, above the table. */
import { describeFilter } from '../format.ts';
import type { Column, Query } from '../types.ts';
import { focusedIn, h } from './dom.ts';

export interface ToolbarActions {
  onSearch: (search: string) => void;
  onRemove: (field: string) => void;
  onClear: () => void;
}

export interface Toolbar {
  element: HTMLDivElement;
  update: (query: Query, columns: readonly Column[]) => void;
}

export function createToolbar(actions: ToolbarActions): Toolbar {
  const search = h('input', {
    type: 'search',
    class: 'search',
    'data-testid': 'search',
    placeholder: 'Search',
    'aria-label': 'Search',
    autocomplete: 'off',
  });
  search.addEventListener('input', () => actions.onSearch(search.value));

  const chips = h('ul', { class: 'chips', 'aria-label': 'Active filters' });
  const clear = h('button', { type: 'button', class: 'link', 'data-testid': 'filter-clear' }, 'Clear all');
  clear.addEventListener('click', () => {
    actions.onClear();
    search.focus();
  });

  const element = h('div', { class: 'toolbar' }, search, chips, clear);

  return {
    element,
    update(query, columns) {
      if (search.value !== query.search) search.value = query.search;

      const focused = focusedIn(element);
      const focusedChip = [...chips.children].findIndex((chip) => chip.contains(focused));

      chips.replaceChildren(
        ...query.filters.flatMap((filter) => {
          const column = columns.find((candidate) => candidate.field === filter.field);
          if (!column) return [];
          const remove = h(
            'button',
            { type: 'button', class: 'remove', 'aria-label': `Remove the filter of ${column.header}` },
            '×',
          );
          remove.addEventListener('click', () => actions.onRemove(filter.field));
          return [h('li', { class: 'chip' }, h('span', {}, describeFilter(column, filter)), remove)];
        }),
      );
      chips.hidden = chips.childElementCount === 0;
      const nothingToClear = query.search === '' && query.filters.length === 0;
      if (nothingToClear && focused === clear) search.focus();
      clear.hidden = nothingToClear;

      // When the chip with the focus is gone, its neighbour gets the focus.
      if (focusedChip >= 0) {
        const next = chips.children[Math.min(focusedChip, chips.childElementCount - 1)];
        const target = next?.querySelector('button') ?? (nothingToClear ? search : clear);
        target.focus();
      }
    },
  };
}
