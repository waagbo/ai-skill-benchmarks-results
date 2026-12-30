// Loading, nothing found and error. Each is in the document only while it applies.
import { h } from './dom.ts';

export type State = 'loading' | 'empty' | 'error';

export const STATE_TEXT = {
  loading: 'Loading',
  empty: 'Nothing found. No rows match the search and the filters.',
  error: 'The rows could not be loaded. Check the connection and try again.',
};

export function stateBlock(state: State, retry: () => void): HTMLElement {
  const block = h('div', { class: 'state', 'data-testid': `table-${state}` });
  if (state === 'loading') {
    block.append(h('span', { class: 'spinner', 'aria-hidden': 'true' }), h('p', {}, 'Loading'));
  } else if (state === 'empty') {
    block.append(h('strong', {}, 'Nothing found'), h('p', {}, 'No rows match the search and the filters.'));
  } else {
    const button = h('button', { type: 'button', class: 'retry', 'data-testid': 'table-retry' }, 'Try again');
    button.addEventListener('click', retry);
    block.append(h('strong', {}, 'The rows could not be loaded'), h('p', {}, 'Check the connection and try again.'), button);
  }
  return block;
}
