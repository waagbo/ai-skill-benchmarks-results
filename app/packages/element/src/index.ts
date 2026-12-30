// Loading this module defines <data-table>. A second copy on the same page leaves the first one in place.
import { DataTableElement } from './element.ts';

export { DataTableElement };
export type * from './types.ts';
export type { Filter, LoadRows, Page, Query, SortedColumn } from './query.ts';

declare global {
  interface HTMLElementTagNameMap {
    'data-table': DataTableElement;
  }
}

if (globalThis.customElements && !customElements.get('data-table')) {
  customElements.define('data-table', DataTableElement);
}
