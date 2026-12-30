const PATHS = {
  sort: 'M8 1.5 12 7H4zM8 14.5 4 9h8z',
  ascending: 'M8 4.5 12 11H4z',
  descending: 'M8 11.5 4 5h8z',
  filter: 'M1.5 2h13L9.7 8.2V14l-3.4-2V8.2z',
  closed: 'M5.5 3 11 8l-5.5 5-1.2-1.3L8.4 8 4.3 4.3z',
  open: 'M3 5.5 8 11l5-5.5-1.3-1.2L8 8.4 4.3 4.3z',
  remove: 'M4.3 3.2 8 6.9l3.7-3.7 1.1 1.1L9.1 8l3.7 3.7-1.1 1.1L8 9.1l-3.7 3.7-1.1-1.1L6.9 8 3.2 4.3z',
};

export type IconName = keyof typeof PATHS;

/** A small decorative picture; the button that holds it carries the name. */
export function icon(name: IconName): SVGSVGElement {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  svg.setAttribute('viewBox', '0 0 16 16');
  svg.setAttribute('aria-hidden', 'true');
  svg.setAttribute('class', `icon icon-${name}`);
  const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
  path.setAttribute('d', PATHS[name]);
  svg.append(path);
  return svg;
}

export function setIcon(svg: SVGSVGElement, name: IconName): void {
  svg.setAttribute('class', `icon icon-${name}`);
  svg.firstElementChild?.setAttribute('d', PATHS[name]);
}
