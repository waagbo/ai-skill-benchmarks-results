/** Builds elements. All text goes in as text nodes, so data is never read as HTML. */

type Attributes = Record<string, string | number | boolean | null | undefined>;

export function h<K extends keyof HTMLElementTagNameMap>(
  tag: K,
  attributes: Attributes = {},
  ...children: (Node | string)[]
): HTMLElementTagNameMap[K] {
  const element = document.createElement(tag);
  for (const [name, value] of Object.entries(attributes)) {
    if (value === undefined || value === null || value === false) continue;
    element.setAttribute(name, value === true ? '' : String(value));
  }
  element.append(...children);
  return element;
}

const ICONS = {
  sort: ['M8 1.5 12 7H4z', 'M8 14.5 4 9h8z'],
  asc: ['M8 4.5 13 11H3z'],
  desc: ['M8 11.5 3 5h10z'],
  filter: ['M1.5 2.5h13L9.8 8.4v4.4l-3.6 1.7V8.4z'],
  closed: ['M5.5 2.9 10.6 8l-5.1 5.1-1.4-1.4L7.8 8 4.1 4.3z'],
  open: ['M2.9 5.5 8 10.6l5.1-5.1-1.4-1.4L8 7.8 4.3 4.1z'],
};

export type IconName = keyof typeof ICONS;

export function icon(name: IconName): SVGSVGElement {
  const namespace = 'http://www.w3.org/2000/svg';
  const svg = document.createElementNS(namespace, 'svg');
  svg.setAttribute('viewBox', '0 0 16 16');
  svg.setAttribute('aria-hidden', 'true');
  svg.setAttribute('focusable', 'false');
  svg.setAttribute('class', `icon icon-${name}`);
  for (const d of ICONS[name]) {
    const path = document.createElementNS(namespace, 'path');
    path.setAttribute('d', d);
    svg.append(path);
  }
  return svg;
}

/** The element with focus inside the shadow root that holds `node`. */
export function focusedIn(node: Node): Element | null {
  return (node.getRootNode() as ShadowRoot | Document).activeElement;
}
