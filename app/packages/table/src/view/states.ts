import { el } from './dom.js';

export type State = 'loading' | 'empty' | 'error';

/** What is shown instead of rows. Each is in the page only while it applies. */
export function createStates(retry: () => void) {
  const element = el('div', { class: 'states' });
  const live = el('div', { class: 'live', role: 'status', 'aria-live': 'polite' });
  let shown: State | undefined;

  const make = (state: State) => {
    const content = el('div', { class: `state ${state}`, 'data-testid': `table-${state}`, part: 'state' });
    if (state === 'loading') {
      content.append(el('span', { class: 'spinner', 'aria-hidden': 'true' }), el('p', {}, 'Loading'));
    } else if (state === 'empty') {
      content.append(
        el('p', { class: 'title' }, 'Nothing found'),
        el('p', {}, 'No rows match the search and the filters.'),
      );
    } else {
      const button = el(
        'button',
        { type: 'button', class: 'retry', 'data-testid': 'table-retry' },
        'Try again',
      );
      button.addEventListener('click', retry);
      content.append(
        el('p', { class: 'title' }, 'The rows could not be loaded'),
        el('p', {}, 'Check the connection and try again.'),
        button,
      );
    }
    return content;
  };

  const announcement = (state: State | undefined, total: number): string => {
    if (state === 'loading') return 'Loading';
    if (state === 'error') return 'The rows could not be loaded';
    if (state === 'empty') return 'Nothing found';
    return total === 1 ? '1 result' : `${new Intl.NumberFormat('en-US').format(total)} results`;
  };

  return {
    element,
    live,
    update(state: State | undefined, total: number): void {
      if (state !== shown) {
        shown = state;
        element.replaceChildren(...(state ? [make(state)] : []));
      }
      const text = announcement(state, total);
      if (live.textContent !== text) live.textContent = text;
    },
  };
}
