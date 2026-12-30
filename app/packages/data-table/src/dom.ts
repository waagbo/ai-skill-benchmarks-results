/** Small helpers for building the DOM. Row values only ever become text nodes. */

type Attributes = Record<string, string | number | boolean | null | undefined>;

export function element<K extends keyof HTMLElementTagNameMap>(
  tag: K,
  attributes: Attributes = {},
  ...children: (Node | string | null)[]
): HTMLElementTagNameMap[K] {
  const node = document.createElement(tag);
  for (const [name, value] of Object.entries(attributes)) {
    if (value === null || value === undefined || value === false) continue;
    node.setAttribute(name, value === true ? '' : String(value));
  }
  for (const child of children) {
    if (child !== null) node.append(child);
  }
  return node;
}

const PATHS = {
  sort: 'M6 1 10 5.25H2zM6 11 2 6.75h8z',
  ascending: 'M6 3 10 9H2z',
  descending: 'M6 9 2 3h8z',
  filter: 'M1 1.5h10L7.25 6v4.75l-2.5-1.5V6z',
  closed: 'M4 2.5 7.5 6 4 9.500',
  open: 'M2.500 4 6 7.500 9.500 4',
  close: 'M3 3l6 6M9 3 3 9',
} as const;

export type Icon = keyof typeof PATHS;

const STROKED: ReadonlySet<Icon> = new Set(['closed', 'open', 'close']);

export function icon(name: Icon): SVGSVGElement {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  svg.setAttribute('viewBox', '0 0 12 12');
  svg.setAttribute('aria-hidden', 'true');
  svg.setAttribute('focusable', 'false');
  svg.setAttribute('class', STROKED.has(name) ? 'icon stroked' : 'icon');
  const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
  path.setAttribute('d', PATHS[name]);
  svg.append(path);
  return svg;
}
