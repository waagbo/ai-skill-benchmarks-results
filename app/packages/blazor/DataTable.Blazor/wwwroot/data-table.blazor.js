// Between the Blazor component and <data-table>. The build puts data-table.js next to this file.
import './data-table.js';

const parse = (utf8) => JSON.parse(new TextDecoder().decode(utf8));
let requests = 0;

export function setUp(table, json) {
  const { rowId, columns, nested, error } = JSON.parse(json);
  table.rowId = rowId;
  table.columns = columns;
  table.nested = nested ?? undefined;
  table.error = error;
}

export function onRetry(table, component) {
  table.addEventListener('retry', () => component.invokeMethodAsync('Retry'));
}

// With a component to ask, the table has a Server source.
export function setSource(table, component) {
  table.loadRows =
    component &&
    (async (query, signal) => {
      const request = ++requests;
      const cancel = () => component.invokeMethodAsync('Cancel', request);
      signal.addEventListener('abort', cancel);
      try {
        return parse(await component.invokeMethodAsync('Load', request, query));
      } finally {
        signal.removeEventListener('abort', cancel);
      }
    });
}

export function reload(table) {
  table.reload();
}

export function setRows(table, utf8) {
  table.rows = utf8 ? parse(utf8) : undefined;
}
