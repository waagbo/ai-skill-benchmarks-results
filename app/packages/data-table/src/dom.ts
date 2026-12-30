// Small DOM helpers. Text of the application only ever goes in as text, never as markup.
type Attributes = Record<string, string | number | boolean | undefined>;

export function h<K extends keyof HTMLElementTagNameMap>(
  tag: K,
  attributes: Attributes = {},
  ...content: (Node | string)[]
): HTMLElementTagNameMap[K] {
  const element = document.createElement(tag);
  for (const [name, value] of Object.entries(attributes)) {
    if (value === undefined || value === false) continue;
    element.setAttribute(name, value === true ? '' : String(value));
  }
  element.append(...content);
  return element;
}

const ICONS = {
  both: ['M8 2 12 7H4Z', 'M8 14 4 9h8Z'],
  asc: ['M8 5 12 11H4Z'],
  desc: ['M8 11 4 5h8Z'],
  filter: ['M2 3h12L9.5 8.5V14l-3-2V8.5Z'],
  right: ['M6 3.5 10.5 8 6 12.5'],
  down: ['M3.500 6 8 10.5 12.500 6'],
};

export function icon(name: keyof typeof ICONS): SVGSVGElement {
  const ns = 'http://www.w3.org/2000/svg';
  const svg = document.createElementNS(ns, 'svg');
  svg.setAttribute('viewBox', '0 0 16 16');
  svg.setAttribute('aria-hidden', 'true');
  svg.setAttribute('class', `icon icon-${name}`);
  for (const d of ICONS[name]) {
    const path = document.createElementNS(ns, 'path');
    path.setAttribute('d', d);
    svg.append(path);
  }
  return svg;
}
