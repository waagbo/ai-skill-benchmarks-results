// Connects the <data-table> element with DataTable.razor.
import './data-table.js';

// Rows and pages arrive as JSON in UTF-8.
const decoder = new TextDecoder();
const fromBytes = (bytes) => JSON.parse(decoder.decode(bytes));

export function attach(element, component) {
  let requests = 0;
  // The component may be gone when a message is on its way to it.
  const call = (method, ...args) => component.invokeMethodAsync(method, ...args);
  const tell = (method, ...args) => call(method, ...args).catch((error) => console.error(error));

  // A new function each time, so that the element sees that the source is another one.
  const createSource = () => async (query, { signal }) => {
    const id = ++requests;
    signal.addEventListener('abort', () => call('CancelLoad', id).catch(() => {}), { once: true });
    return fromBytes(await call('LoadRows', id, query));
  };
  // Calls into .NET run on the same thread as the page, so the new rows are painted first.
  let listening = false;
  const afterPaint = (action) =>
    document.hidden ? setTimeout(action) : requestAnimationFrame(() => setTimeout(action));
  const changed = ({ detail }) => {
    if (listening) afterPaint(() => tell('NotifyQueryChanged', detail));
  };
  const retry = () => tell('NotifyRetry');

  element.addEventListener('querychange', changed);
  element.addEventListener('retry', retry);

  return {
    // Holds the properties that have changed. The order matters: rows and source come last.
    update(changes, rows) {
      if ('listening' in changes) listening = changes.listening;
      for (const name of ['columns', 'nested', 'rowId', 'label', 'loading', 'error']) {
        if (name in changes) element[name] = changes[name];
      }
      if (changes.pageSize != null) {
        element.pageSize = changes.pageSize === 'all' ? 'all' : Number(changes.pageSize);
      }
      if ('hasSource' in changes) element.source = changes.hasSource ? createSource() : null;
      if (rows) element.rows = fromBytes(rows) ?? [];
    },
    reload() {
      element.reload();
    },
    dispose() {
      element.removeEventListener('querychange', changed);
      element.removeEventListener('retry', retry);
    },
  };
}
