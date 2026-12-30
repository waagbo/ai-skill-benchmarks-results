/** Loading this module defines `<data-table>`. */
import { DataTableElement } from './element.ts';

export { DataTableElement };
export type {
  Choice,
  Column,
  ColumnType,
  DataTableEventMap,
  Filter,
  NestedTable,
  Page,
  PageSize,
  Query,
  Row,
  Sort,
  SortDirection,
  Source,
  StatusColor,
} from './types.ts';

if (typeof customElements !== 'undefined' && !customElements.get('data-table')) {
  customElements.define('data-table', DataTableElement);
}

declare global {
  interface HTMLElementTagNameMap {
    'data-table': DataTableElement;
  }
}
