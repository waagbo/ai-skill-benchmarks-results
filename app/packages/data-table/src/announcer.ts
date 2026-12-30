// What a screen reader is told: loading, errors, and how many rows match after a change.
import { h } from './dom.ts';
import { formatCount } from './format.ts';
import { STATE_TEXT, type State } from './states.ts';

export class Announcer {
  readonly element = h('div', { class: 'sr-only', role: 'status' });
  /** The search and filters that the last count was for, and the count itself. */
  #counted: string | undefined;
  #interrupted = false;

  update(state: State | undefined, total: number | undefined, chosen: string, narrowed: boolean, locale: string | undefined): void {
    if (state === 'loading' || state === 'error') {
      this.#say(STATE_TEXT[state]);
      this.#interrupted = true;
      return;
    }
    if (total === undefined) return;
    const counted = `${chosen}|${total}`;
    const first = this.#counted === undefined && !narrowed;
    if (counted === this.#counted && !this.#interrupted) return;
    this.#counted = counted;
    this.#interrupted = false;
    if (first && state !== 'empty') return;
    this.#say(state === 'empty' ? STATE_TEXT.empty : total === 1 ? '1 row matches' : `${formatCount(total, locale)} rows match`);
  }

  #say(text: string): void {
    // A screen reader passes over a text that is the same as before, unless something differs.
    this.element.textContent = this.element.textContent === text && !text.startsWith('Loading') ? `${text}\u00a0` : text;
  }
}
