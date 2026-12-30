// Every colour is a custom property. Applications set --data-table-*; the rules use --_*, which fall back to the defaults.
// Each colour's default in the light theme and in the dark one. First those a Choice can name.
const dots = {
  grey: ['#8a94a6', '#9aa4b5'],
  purple: ['#8b5cf6', '#a78bfa'],
  blue: ['#2f7de1', '#5ea2f5'],
  green: ['#1f9d63', '#3ecf8e'],
  orange: ['#d9730f', '#f59e4a'],
} satisfies Record<string, [light: string, dark: string]>;

const colours = {
  text: ['#1b2330', '#e6e9ef'],
  muted: ['#5b6675', '#a3adbb'],
  background: ['#ffffff', '#151a22'],
  'header-background': ['#f6f7f9', '#1f2630'],
  'nested-background': ['#fafbfc', '#1a202a'],
  border: ['#dfe2e6', '#333c4a'],
  accent: ['#1a5dbf', '#7db0ff'],
  shadow: ['#1b233029', '#00000080'],
  ...dots,
} satisfies Record<string, [light: string, dark: string]>;

/** The colour names a Choice can use. */
export const dotColours: readonly string[] = Object.keys(dots);

const css = `
:host {
  display: block;
  color-scheme: light dark;
  ${Object.entries(colours)
    .map(([name, [light, dark]]) => `--_${name}: var(--data-table-${name}, light-dark(${light}, ${dark}));`)
    .join('\n  ')}
}
:host([theme='light']) { color-scheme: light; }
:host([theme='dark']) { color-scheme: dark; }
:host([hidden]) { display: none; }
:focus-visible { outline: 2px solid var(--_accent); outline-offset: 1px; }
.frame {
  border: 1px solid var(--_border);
  border-radius: 8px;
  background: var(--_background);
  color: var(--_text);
  font-size: 0.875rem;
}
.toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem 0.75rem;
  padding: 0.625rem 0.75rem;
  border-bottom: 1px solid var(--_border);
}
.toolbar input {
  box-sizing: border-box;
  width: 16rem;
  max-width: 100%;
  height: 2rem;
  padding: 0 0.75rem;
  border: 1px solid var(--_border);
  border-radius: 6px;
  background: var(--_background);
  color: var(--_text);
  font: inherit;
}
.toolbar input::placeholder { color: var(--_muted); }
.chips { display: flex; flex-wrap: wrap; gap: 0.5rem; margin: 0; padding: 0; list-style: none; }
.chips li {
  display: flex;
  align-items: center;
  gap: 0.25rem;
  padding: 0.1875rem 0.25rem 0.1875rem 0.75rem;
  border: 1px solid var(--_border);
  border-radius: 1rem;
  background: var(--_header-background);
  overflow-wrap: anywhere;
}
.chips button, .clear { border: 0; background: none; font: inherit; cursor: pointer; }
.chips button { flex: none; width: 1.5rem; height: 1.5rem; padding: 0; border-radius: 50%; color: var(--_text); }
.clear { padding: 0.25rem; border-radius: 4px; color: var(--_accent); }
.scroll {
  overflow: auto;
  max-height: var(--data-table-height, 35rem);
  /* Room for the scrollbar is kept, so that no column changes width when the rows stop filling the height. */
  scrollbar-gutter: stable;
  /* The drawing of long pages keeps the visible rows in place itself. */
  overflow-anchor: none;
  /* What is scrolled into view, by focus or the page keys, is not left under the headings. */
  scroll-padding-top: 2.5rem;
}
table { width: 100%; border-collapse: separate; border-spacing: 0; white-space: nowrap; }
th, td { height: 2.5rem; padding: 0 0.75rem; text-align: left; border-bottom: 1px solid var(--_border); }
/* Digits of one width, so that column widths do not depend on which numbers and ids are drawn. */
td { font-variant-numeric: tabular-nums; }
th:first-child, td:first-child { padding-left: 1rem; }
th:last-child, td:last-child { padding-right: 1rem; }
th { position: sticky; top: 0; z-index: 1; background: var(--_header-background); font-weight: 600; -webkit-user-select: none; user-select: none; }
.sort {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  padding: 0.25rem 0;
  border: 0;
  border-radius: 4px;
  background: none;
  color: inherit;
  font: inherit;
  cursor: pointer;
}
.sort-mark { fill: currentColor; color: var(--_muted); }
/* Room for one digit is always there, so that no width changes when a place appears. */
.sort-place { width: 1ch; color: var(--_accent); font-size: 0.75rem; }
th[aria-sort] .sort-mark { color: var(--_accent); }
th[aria-sort=ascending] .down, th[aria-sort=descending] .up { display: none; }
th[aria-sort=ascending] .up { transform: translateY(3.5px); }
th[aria-sort=descending] .down { transform: translateY(-3.5px); }
.filter {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 1.5rem;
  height: 1.5rem;
  padding: 0;
  border: 0;
  border-radius: 4px;
  background: none;
  color: var(--_muted);
  vertical-align: middle;
  cursor: pointer;
}
.filter svg { fill: currentColor; }
.filter[data-active] { color: var(--_accent); }
.filter[aria-expanded=true] { background: var(--_border); }
/* A popover: above everything else, at the place the script gives it. What it takes from its heading is undone. */
.filter-panel {
  position: fixed;
  inset: auto;
  margin: 0;
  box-sizing: border-box;
  min-width: 14rem;
  max-width: calc(100vw - 8px);
  max-height: calc(100vh - 8px);
  overflow: auto;
  padding: 0.75rem 1rem;
  border: 1px solid var(--_border);
  border-radius: 8px;
  background: var(--_background);
  color: var(--_text);
  box-shadow: 0 4px 16px var(--_shadow);
  font-weight: 400;
  text-align: left;
  white-space: normal;
  -webkit-user-select: text;
  user-select: text;
}
.filter-panel > * + * { margin-top: 0.5rem; }
.filter-title { font-weight: 600; }
.filter-panel label { display: flex; align-items: center; gap: 0.5rem; cursor: pointer; }
.filter-panel input[type=checkbox] { margin: 0; accent-color: var(--_accent); }
.range { display: flex; gap: 0.75rem; }
.filter-panel .range label { flex-direction: column; align-items: stretch; gap: 0.25rem; width: 9rem; cursor: auto; }
.range span { color: var(--_muted); font-size: 0.8125rem; }
.filter-panel input:not([type=checkbox]) {
  box-sizing: border-box;
  width: 100%;
  height: 2rem;
  padding: 0 0.5rem;
  border: 1px solid var(--_border);
  border-radius: 6px;
  background: var(--_background);
  color: var(--_text);
  font: inherit;
}
tbody:last-child > tr:last-child > td { border-bottom: 0; }
.spacer > tr > td { padding: 0; border: 0; }
/* The widest value of each column, which takes up width and nothing else. */
.widths > tr > td { height: 0; padding-top: 0; padding-bottom: 0; border: 0; }
.widths div { height: 0; overflow: hidden; visibility: hidden; }
.widths div::after { content: attr(data-text); }
.number { text-align: right; }
/* With a Server source, what a cell holds takes no part in the column's width: text longer than the room wraps. */
.value { contain: inline-size; white-space: normal; overflow-wrap: anywhere; }
.opener { width: 1.5rem; padding-right: 0; }
.unseen { display: block; width: 0; height: 0; overflow: hidden; }
.open {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 1.5rem;
  height: 1.5rem;
  padding: 0;
  border: 0;
  border-radius: 4px;
  background: none;
  color: var(--_muted);
  cursor: pointer;
}
.open[aria-expanded=true] svg { transform: rotate(90deg); }
.detail > td { padding: 0.75rem 0.75rem 0.75rem 2.5rem; background: var(--_nested-background); }
/* A Nested table takes the width there is, and never widens the columns above it. */
.nested {
  contain: inline-size;
  overflow: auto;
  border: 1px solid var(--_border);
  border-radius: 8px;
  background: var(--_background);
}
.nested th { position: static; }
.dot { display: inline-block; width: 0.5rem; height: 0.5rem; margin-right: 0.4rem; border-radius: 50%; }
.state {
  position: sticky;
  left: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 0.75rem;
  min-height: 10rem;
  color: var(--_muted);
  text-align: center;
}
.state strong { color: var(--_text); }
.state button {
  padding: 0.375rem 0.875rem;
  border: 1px solid var(--_border);
  border-radius: 6px;
  background: var(--_header-background);
  color: var(--_text);
  font: inherit;
  cursor: pointer;
}
.announcement { height: 0; overflow: hidden; }
.spinner {
  width: 1.25rem;
  height: 1.25rem;
  border: 2px solid var(--_border);
  border-top-color: var(--_accent);
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
}
@keyframes spin { to { transform: rotate(1turn); } }
@media (prefers-reduced-motion: reduce) { .spinner { animation: none; } }
.pager {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: 0.5rem 1.25rem;
  padding: 0.625rem 0.75rem 0.625rem 1rem;
  border-top: 1px solid var(--_border);
  font-variant-numeric: tabular-nums;
}
.pager [data-testid=page-info] { margin-right: auto; }
.pager select, .pager button {
  height: 2rem;
  border: 1px solid var(--_border);
  border-radius: 6px;
  background: var(--_background);
  color: var(--_text);
  font: inherit;
}
.pager select { margin-left: 0.25rem; padding: 0 0.25rem 0 0.5rem; }
.pager button { width: 2rem; font-size: 1.125rem; line-height: 1; cursor: pointer; }
.pager button:disabled { opacity: 0.4; cursor: default; }
.page-buttons { display: flex; gap: 0.25rem; }
`;

let sheet: CSSStyleSheet | undefined;

/** Made on first use, so that the module can be imported outside a browser. */
export function styleSheet(): CSSStyleSheet {
  if (!sheet) {
    sheet = new CSSStyleSheet();
    sheet.replaceSync(css);
  }
  return sheet;
}
