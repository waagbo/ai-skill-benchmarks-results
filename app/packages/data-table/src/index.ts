/** Importing this module defines `<data-table>`. */
import { DataTableElement } from './element.ts';

export { DataTableElement };
export { queryRows } from './query.ts';
export type * from './types.ts';

declare global {
  interface HTMLElementTagNameMap {
    'data-table': DataTableElement;
  }
  interface HTMLElementEventMap {
    querychange: CustomEvent<import('./types.ts').Query>;
    retry: CustomEvent<null>;
  }
}

// Two copies of the module on one page must not fight over the name.
if (globalThis.customElements && !customElements.get('data-table')) {
  customElements.define('data-table', DataTableElement);
}
