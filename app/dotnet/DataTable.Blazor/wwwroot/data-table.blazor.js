// The bridge between the Razor component and the element. Loading it defines <data-table>.
import './data-table.js';

const connections = new WeakMap();
let requests = 0;

const parse = (utf8Json) => JSON.parse(new TextDecoder().decode(utf8Json));

export function connect(element, dotNet) {
  const changed = (event) => dotNet.invokeMethodAsync('OnQueryChange', JSON.stringify(event.detail));
  element.addEventListener('data-table-query-change', changed);
  const retry = () => dotNet.invokeMethodAsync('OnRetryRequested');
  element.addEventListener('data-table-retry', retry);

  /** The data source of the element when the application has a data provider. */
  const provider = async (query, { signal }) => {
    const id = ++requests;
    const cancel = () => dotNet.invokeMethodAsync('Cancel', id);
    signal.addEventListener('abort', cancel, { once: true });
    try {
      return parse(await dotNet.invokeMethodAsync('Load', id, JSON.stringify(query)));
    } finally {
      signal.removeEventListener('abort', cancel);
    }
  };

  const listeners = [
    ['data-table-query-change', changed],
    ['data-table-retry', retry],
  ];
  connections.set(element, { provider, listeners });
}

/** Assigns the properties that have changed, in the order given, and then the rows. */
export function update(element, json, utf8Rows) {
  const connection = connections.get(element);
  if (!connection) return;
  for (const [name, value] of Object.entries(JSON.parse(json))) {
    if (name === 'provided') element.dataSource = value ? connection.provider : undefined;
    else element[name] = value ?? undefined;
  }
  if (utf8Rows) element.rows = parse(utf8Rows);
}

export function reload(element) {
  element.reload();
}

export function disconnect(element) {
  for (const [type, listener] of connections.get(element)?.listeners ?? []) {
    element.removeEventListener(type, listener);
  }
  connections.delete(element);
}
