// Connects the <data-table> element to the DataTable component in .NET.
import './data-table.js';

export function attach(element, component) {
  let requests = 0;
  let disposed = false;

  const createSource = () => (query, { signal }) => {
    const request = ++requests;
    // The abort can come while Blazor is drawing, when Blazor removes the element,
    // and .NET cannot be called then. So the call waits for the next task.
    const cancel = () =>
      setTimeout(() => {
        if (!disposed) component.invokeMethodAsync('CancelLoad', request);
      });
    signal.addEventListener('abort', cancel);
    return component.invokeMethodAsync('LoadPage', request, query);
  };

  const queryChanged = (event) => component.invokeMethodAsync('QueryChanged', event.detail);
  const retried = () => component.invokeMethodAsync('Retried');
  element.addEventListener('query-change', queryChanged);
  element.addEventListener('retry', retried);

  return {
    set({ hasSource, ...properties }) {
      Object.assign(element, properties);
      if (hasSource !== undefined) element.source = hasSource ? createSource() : undefined;
    },
    reload() {
      element.reload();
    },
    dispose() {
      disposed = true;
      element.removeEventListener('query-change', queryChanged);
      element.removeEventListener('retry', retried);
      // The .NET object goes away, so the element must not call it again.
      if (element.source) element.source = undefined;
    },
  };
}
