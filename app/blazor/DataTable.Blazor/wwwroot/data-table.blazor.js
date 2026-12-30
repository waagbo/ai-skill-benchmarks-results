// Between the Blazor component and the <data-table> element.
import './data-table.js';

const connected = new WeakMap();

export function connect(element, component) {
  const listeners = new AbortController();
  const { signal } = listeners;
  element.addEventListener('view-change', event => component.invokeMethodAsync('ViewChanged', event.detail), { signal });
  element.addEventListener('retry', () => component.invokeMethodAsync('Retried'), { signal });
  let requests = 0;
  // One function for the element, so that it loads anew only when the component says so.
  const load = (view, { signal }) => {
    const request = ++requests;
    signal.addEventListener('abort', () => component.invokeMethodAsync('Cancel', request).catch(() => {}));
    return component.invokeMethodAsync('Load', request, view);
  };
  connected.set(element, { listeners, load: () => (view, options) => load(view, options) });
}

// The order in which the element takes them: what it needs to draw first, the page last.
const PROPERTIES = ['label', 'locale', 'theme', 'columns', 'nested', 'loading', 'error', 'rows', 'search', 'filters', 'sort', 'pageSize', 'page'];

export function set(element, changes) {
  for (const name of PROPERTIES) {
    if (name in changes) element[name] = changes[name] ?? undefined;
  }
  if ('load' in changes) element.loadRows = changes.load ? connected.get(element).load() : undefined;
}

export const view = element => element.view;

export function disconnect(element) {
  connected.get(element)?.listeners.abort();
  connected.delete(element);
}
