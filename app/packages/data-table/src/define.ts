import { DataTableElement } from './element.ts';

/** Defines `<data-table>`. Two copies of the module can be on a page, one inside a bundle. */
export function define(): void {
  if (globalThis.customElements && !customElements.get('data-table')) {
    customElements.define('data-table', DataTableElement);
  }
}
