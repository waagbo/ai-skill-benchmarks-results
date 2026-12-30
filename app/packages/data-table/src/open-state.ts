// Which rows are open, and how the nested table of each is sorted. It is kept by the row's
// `id`, so that it outlives sorting, paging and new rows from the application or a server.
import { value } from './query.ts';
import type { SortColumn } from './types.ts';

export interface RowState {
  open: boolean;
  /** The sort order of the row's nested table. */
  sort: SortColumn[];
  /** The rows of that table. */
  rows: RowStates;
}

export function keyOf(row: object): unknown {
  return value(row, 'id') ?? row;
}

/**
 * The states of the rows of one table: by id, or by the object itself for a row without one.
 * Only rows that were opened have one.
 */
export class RowStates {
  readonly #byId = new Map<unknown, RowState>();
  // Held weakly: the state of a row without an id goes when the application drops the row.
  readonly #byRow = new WeakMap<object, RowState>();
  #any = false;

  /** Whether any row has a state. */
  get any(): boolean {
    return this.#any;
  }

  of(row: object): RowState | undefined {
    const key = keyOf(row);
    return key === row ? this.#byRow.get(row) : this.#byId.get(key);
  }

  add(row: object): RowState {
    const state: RowState = { open: false, sort: [], rows: new RowStates() };
    const key = keyOf(row);
    if (key === row) this.#byRow.set(row, state);
    else this.#byId.set(key, state);
    this.#any = true;
    return state;
  }
}
