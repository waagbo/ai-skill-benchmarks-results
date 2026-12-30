import { DataTableElement } from './data-table.js';

export { DataTableElement };
export type * from './types.js';

declare global {
  interface HTMLElementTagNameMap {
    'data-table': DataTableElement;
  }
  interface GlobalEventHandlersEventMap {
    'data-table-query-change': CustomEvent<import('./types.js').TableQuery>;
    'data-table-retry': CustomEvent<void>;
  }
}

if (typeof customElements !== 'undefined' && !customElements.get('data-table')) {
  customElements.define('data-table', DataTableElement);
}
