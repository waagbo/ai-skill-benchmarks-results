// Rows from a server, one view at a time: what shows is always the answer to the latest view.
import { rowsOf } from './query.ts';
import type { LoadRows, View } from './types.ts';
import { sameValue } from './view.ts';

export const TIMEOUT_MS = 10_000;
/** How long typing has to pause before a request is sent. */
export const TYPING_MS = 200;

export class RemoteRows {
  status: 'loading' | 'ready' | 'error' = 'loading';
  /** The rows of the latest view, once its answer is here. */
  rows: object[] | undefined;

  readonly #load: LoadRows;
  readonly #changed: () => void;
  #view: View | undefined;
  /** The search and filters that the last total was for. */
  #counted: { search: string; filters: View['filters']; total: number } | undefined;
  #request: AbortController | undefined;
  #typing: ReturnType<typeof setTimeout> | undefined;
  #timeout: ReturnType<typeof setTimeout> | undefined;

  constructor(load: LoadRows, changed: () => void) {
    this.#load = load;
    this.#changed = changed;
  }

  request(view: View, typed: boolean): void {
    if (this.#view && sameValue(view, this.#view)) return;
    this.#giveUp();
    this.#view = structuredClone(view);
    this.status = 'loading';
    this.rows = undefined;
    if (typed) this.#typing = setTimeout(() => this.#send(), TYPING_MS);
    else this.#send();
  }

  retry(): void {
    if (this.status !== 'error') return;
    this.status = 'loading';
    this.#send();
    this.#changed();
  }

  /** How many rows match the search and filters of this view, if a server has said so. */
  totalFor({ search, filters }: View): number | undefined {
    const counted = this.#counted;
    return counted && counted.search === search && sameValue(counted.filters, filters) ? counted.total : undefined;
  }

  dispose(): void {
    this.#giveUp();
  }

  #giveUp(): void {
    clearTimeout(this.#typing);
    clearTimeout(this.#timeout);
    this.#request?.abort();
    this.#request = undefined;
  }

  #send(): void {
    const view = this.#view!;
    const request = new AbortController();
    this.#request = request;
    // An answer counts only while its request is the latest one.
    const current = () => this.#request === request;
    const fail = () => {
      if (!current()) return;
      this.#giveUp();
      this.status = 'error';
      this.#changed();
    };
    this.#timeout = setTimeout(fail, TIMEOUT_MS);
    new Promise<Awaited<ReturnType<LoadRows>>>(resolve => resolve(this.#load(structuredClone(view), { signal: request.signal }))).then(page => {
      if (!current()) return;
      if (!Array.isArray(page?.rows) || !Number.isInteger(page.total) || page.total < 0) return fail();
      clearTimeout(this.#timeout);
      this.#request = undefined;
      this.rows = rowsOf(page.rows);
      this.#counted = { search: view.search, filters: view.filters, total: page.total };
      this.status = 'ready';
      this.#changed();
    }, fail);
  }
}
