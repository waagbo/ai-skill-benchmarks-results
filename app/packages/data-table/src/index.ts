/** Importing this module defines `<data-table>`. */
import { DataTableElement } from './data-table.js';

export { DataTableElement };
export type * from './types.js';

declare global {
  interface HTMLElementTagNameMap {
    'data-table': DataTableElement;
  }
}

if (typeof customElements !== 'undefined' && !customElements.get('data-table')) {
  customElements.define('data-table', DataTableElement);
}
