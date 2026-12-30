import { define } from './define.ts';
import { DataTableElement } from './element.ts';

export { DataTableElement };
export type * from './types.ts';

declare global {
  interface HTMLElementTagNameMap {
    'data-table': DataTableElement;
  }
}

define();
