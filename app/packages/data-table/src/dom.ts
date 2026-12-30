/** Small helpers to build the DOM. Values are always set as text or attributes, never as HTML. */

type Attributes = Record<string, string | number | boolean | null | undefined>;

export function h<Tag extends keyof HTMLElementTagNameMap>(
  tag: Tag,
  attributes: Attributes = {},
  ...children: Array<Node | string | null>
): HTMLElementTagNameMap[Tag] {
  const element = document.createElement(tag);
  setAttributes(element, attributes);
  for (const child of children) {
    if (child !== null) element.append(child);
  }
  return element;
}

export function setAttributes(element: Element, attributes: Attributes): void {
  for (const [name, value] of Object.entries(attributes)) {
    if (value === null || value === undefined || value === false) element.removeAttribute(name);
    else element.setAttribute(name, value === true ? '' : String(value));
  }
}

const ICONS = {
  sort: 'M8 1.5 12.5 7h-9zM8 14.5 3.5 9h9z',
  asc: 'M8 4.5 12.5 11h-9z',
  desc: 'M8 11.5 3.5 5h9z',
  filter: 'M1.5 2.5h13L9.8 8.4v4.4l-3.6 1.7V8.4z',
  closed: 'M5.5 3.5 10.5 8l-5 4.5',
  opened: 'M3.5 5.5 8 10.5l4.5-5',
  remove: 'M4 4l8 8M12 4l-8 8',
} as const;

const OUTLINED = new Set<keyof typeof ICONS>(['closed', 'opened', 'remove']);

export function icon(name: keyof typeof ICONS): SVGSVGElement {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  setAttributes(svg, {
    viewBox: '0 0 16 16',
    class: OUTLINED.has(name) ? 'icon outlined' : 'icon',
    'data-icon': name,
    'aria-hidden': 'true',
    focusable: 'false',
  });
  const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
  path.setAttribute('d', ICONS[name]);
  svg.append(path);
  return svg;
}

/** Shows the icon with this name inside an element, replacing another one if needed. */
export function setIcon(element: Element, name: keyof typeof ICONS): void {
  const current = element.querySelector(':scope > .icon');
  if (current?.getAttribute('data-icon') === name) return;
  if (current) current.replaceWith(icon(name));
  else element.append(icon(name));
}

/**
 * Makes the children of `parent` equal to `wanted`. Nodes that stay are not moved
 * when their order is unchanged, so they keep the focus.
 *
 * New nodes go in before old ones are taken out, so the content is never shorter in
 * between. Removing a focused element makes the browser lay out the page at once, and
 * content that is short at that moment would move the scroll position.
 */
export function reconcile(parent: Element, wanted: ReadonlyArray<Element>): void {
  const keep = new Set(wanted);
  let cursor = parent.firstElementChild;
  for (const node of wanted) {
    while (cursor && !keep.has(cursor)) cursor = cursor.nextElementSibling;
    if (node === cursor) cursor = cursor.nextElementSibling;
    else parent.insertBefore(node, cursor);
  }
  for (const child of [...parent.children]) {
    if (!keep.has(child)) child.remove();
  }
}
