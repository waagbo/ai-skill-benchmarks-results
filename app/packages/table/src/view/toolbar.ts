import { el } from './dom.js';
import { icon } from './icons.js';

export interface ToolbarHandlers {
  search(text: string): void;
  /** Milliseconds after the last key before the text takes effect. */
  typingDelay(): number;
  remove(field: string): void;
  clear(): void;
}

export interface Chip {
  field: string;
  text: string;
}

/** Above the table: the search field, the active filters and "Clear all". */
export function createToolbar(handlers: ToolbarHandlers) {
  const input = el('input', {
    type: 'search',
    class: 'search',
    'data-testid': 'search',
    'aria-label': 'Search',
    placeholder: 'Search',
    autocomplete: 'off',
    part: 'search',
  });
  const chips = el('ul', { class: 'chips', 'aria-label': 'Active filters' });
  const clear = el(
    'button',
    { type: 'button', class: 'clear', 'data-testid': 'filter-clear', part: 'clear-button' },
    'Clear all',
  );
  const element = el('div', { class: 'toolbar', part: 'toolbar' }, input, chips);
  const typing = createDelayed();
  let shown = '[]';
  /** The search last written to the field. Unset when the field has to be written again. */
  let written: string | undefined = '';
  /** Forgets typed text that has not taken effect. */
  const cancelTyping = () => {
    typing.cancel();
    written = undefined;
  };
  /** Where the focus goes once a removed chip is gone. */
  let focusAfter: number | undefined;

  clear.addEventListener('click', () => {
    cancelTyping();
    input.focus();
    handlers.clear();
  });

  function chip({ field, text }: Chip, index: number): HTMLLIElement {
    const remove = el(
      'button',
      { type: 'button', class: 'remove', 'aria-label': `Remove filter ${text}` },
      icon('remove'),
    );
    remove.addEventListener('click', () => {
      focusAfter = index;
      handlers.remove(field);
    });
    return el('li', { class: 'chip', part: 'chip' }, el('span', {}, text), remove);
  }
  input.addEventListener('input', () =>
    typing.run(() => handlers.search(input.value), handlers.typingDelay()),
  );

  return {
    element,
    /** For when the application sets the search. */
    cancelTyping,
    update({ search, filters }: { search: string; filters: readonly Chip[] }): void {
      // Written only when the search changes: a redraw can come between a key press and its handling here.
      if (!typing.waiting() && search !== written) {
        if (input.value !== search) input.value = search;
        written = search;
      }

      const next = JSON.stringify(filters);
      if (next !== shown) {
        shown = next;
        chips.replaceChildren(...filters.map(chip));
        if (focusAfter !== undefined) {
          const buttons = chips.querySelectorAll('button');
          (buttons[Math.min(focusAfter, buttons.length - 1)] ?? input).focus();
          focusAfter = undefined;
        }
      }
      // "Clear all" is in the page only while there is something to clear.
      const clearable = search.trim() !== '' || filters.length > 0;
      if (clearable && !clear.isConnected) element.append(clear);
      if (!clearable) clear.remove();
    },
  };
}

/** Runs the latest of the functions given, once no new one has come for a while. */
export function createDelayed() {
  let timer: ReturnType<typeof setTimeout> | undefined;
  let waiting: (() => void) | undefined;
  const cancel = () => {
    clearTimeout(timer);
    waiting = undefined;
  };
  /** Runs what is waiting now. */
  const flush = () => {
    const action = waiting;
    cancel();
    action?.();
  };
  return {
    cancel,
    flush,
    waiting: () => waiting !== undefined,
    run(action: () => void, delay: number): void {
      cancel();
      waiting = action;
      timer = setTimeout(flush, delay);
    },
  };
}
