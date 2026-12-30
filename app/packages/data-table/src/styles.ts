// A constructed stylesheet, so that the table also works where a page forbids inline styles.
const CSS = `
:host {
  color-scheme: light dark;
  --_background: var(--data-table-background, light-dark(#ffffff, #14181e));
  --_text: var(--data-table-text, light-dark(#1c2430, #e6e9ee));
  --_muted: var(--data-table-muted-text, light-dark(#5b6573, #a3adbb));
  --_border: var(--data-table-border, light-dark(#dde1e7, #333b46));
  --_head: var(--data-table-header-background, light-dark(#f6f7f9, #1c222a));
  --_nested: var(--data-table-nested-background, light-dark(#f9fafb, #181d24));
  --_accent: var(--data-table-accent, light-dark(#1a5dc0, #6ea8fe));
  --_chip: var(--data-table-chip-background, light-dark(#f4f6f8, #222933));
  --_grey: var(--data-table-status-grey, light-dark(#8a94a6, #9aa4b5));
  --_purple: var(--data-table-status-purple, light-dark(#8b5cf6, #a78bfa));
  --_blue: var(--data-table-status-blue, light-dark(#2f7de1, #60a5fa));
  --_green: var(--data-table-status-green, light-dark(#1f9d55, #4ade80));
  --_orange: var(--data-table-status-orange, light-dark(#e0652b, #fb923c));
  display: flex;
  flex-direction: column;
  position: relative;
  min-width: 0;
  max-height: 40rem;
  overflow: hidden;
  box-sizing: border-box;
  border: 1px solid var(--_border);
  border-radius: 0.5rem;
  background: var(--_background);
  color: var(--_text);
  font-size: 0.875rem;
  line-height: 1.4;
  text-align: left;
}
:host([hidden]) { display: none; }
:host([theme="light"]) { color-scheme: light; }
:host([theme="dark"]) { color-scheme: dark; }
[hidden] { display: none !important; }
.sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); white-space: nowrap; }
button, input, select { font: inherit; color: inherit; }
button { cursor: pointer; border: 0; background: none; padding: 0; border-radius: 0.25rem; }
button:disabled { cursor: default; opacity: 0.4; }
input:not([type="checkbox"]), select {
  box-sizing: border-box;
  border: 1px solid var(--_border);
  border-radius: 0.375rem;
  background: var(--_background);
  padding: 0.4rem 0.75rem;
}
:focus-visible { outline: 2px solid var(--_accent); outline-offset: 1px; }
.icon { width: 0.875rem; height: 0.875rem; fill: currentColor; flex: none; }
.icon-right, .icon-down { fill: none; stroke: currentColor; stroke-width: 2; }

.toolbar { display: flex; flex-wrap: wrap; align-items: center; gap: 0.5rem 0.75rem; padding: 0.875rem; border-bottom: 1px solid var(--_border); }
.search { width: 22rem; max-width: 100%; }
.chips { display: contents; }
.chip { display: inline-flex; align-items: center; gap: 0.4rem; max-width: 100%; padding: 0.25rem 0.5rem 0.25rem 0.75rem; border: 1px solid var(--_border); border-radius: 2rem; background: var(--_chip); }
.chip span { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.chip button { min-width: 1.5rem; height: 1.5rem; }
.clear { color: var(--_accent); padding: 0.25rem; }

/* The padding keeps a control that gets the focus from ending up under the headings. */
.scroller { flex: 1 1 auto; min-height: 0; overflow: auto; scrollbar-gutter: stable; overflow-anchor: none; scroll-padding-top: 2.75rem; }
.scroller:focus-visible { outline-offset: -2px; }
table { width: 100%; table-layout: fixed; border-collapse: separate; border-spacing: 0; }
th, td {
  box-sizing: border-box;
  height: 2.5rem;
  padding: 0 0.75rem;
  border-bottom: 1px solid var(--_border);
  overflow: hidden;
  white-space: nowrap;
  text-overflow: ellipsis;
  text-align: left;
  vertical-align: middle;
}
thead th, thead td { background: var(--_head); font-weight: 600; }
.scroller > table > thead > tr > * { position: sticky; top: 0; z-index: 1; }
.expander { padding: 0 0.5rem; text-align: center; }
.expander button { width: 1.75rem; height: 1.75rem; display: inline-grid; place-items: center; color: var(--_muted); }
.type-number { text-align: right; font-variant-numeric: tabular-nums; }
.head { display: flex; align-items: center; gap: 0.25rem; }
.type-number .head { justify-content: flex-end; }
.sort { display: inline-flex; align-items: center; gap: 0.25rem; min-width: 0; min-height: 1.75rem; font-weight: 600; white-space: nowrap; }
.sort .name { overflow: hidden; text-overflow: ellipsis; }
.sort .mark { display: inline-flex; }
thead { user-select: none; }
th { cursor: pointer; }
.sort .icon { color: var(--_muted); }
.sort .icon-asc, .sort .icon-desc { color: var(--_accent); }
.place { font-size: 0.75rem; color: var(--_accent); }
.filter { display: inline-grid; place-items: center; flex: none; width: 1.75rem; height: 1.75rem; color: var(--_muted); }
.filter.active { color: var(--_accent); }
.filter[aria-expanded="true"] { background: var(--_border); }
.dot { display: inline-block; width: 0.5rem; height: 0.5rem; margin-right: 0.4rem; border-radius: 50%; vertical-align: 0.05rem; background: var(--_grey); }
.color-purple { background: var(--_purple); }
.color-blue { background: var(--_blue); }
.color-green { background: var(--_green); }
.color-orange { background: var(--_orange); }
tr.spacer > td { height: 0; padding: 0; border: 0; }
tr.detail > td { height: auto; padding: 0.75rem 0.75rem 0.75rem 3rem; background: var(--_nested); white-space: normal; }
.nested { border: 1px solid var(--_border); border-radius: 0.375rem; overflow: hidden; background: var(--_background); }
.nested > table > tbody > tr:last-child > td { border-bottom: 0; }

.state { position: sticky; left: 0; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 0.5rem; min-height: 12rem; padding: 1rem; box-sizing: border-box; text-align: center; color: var(--_muted); }
.state strong { color: var(--_text); }
.state p { margin: 0; }
.retry { padding: 0.35rem 0.9rem; border: 1px solid var(--_border); background: var(--_head); color: var(--_text); }
.spinner { width: 1.5rem; height: 1.5rem; border: 2px solid var(--_border); border-top-color: var(--_accent); border-radius: 50%; animation: spin 0.8s linear infinite; }
@keyframes spin { to { transform: rotate(1turn); } }
@media (forced-colors: active) { .filter.active { outline: 1px solid; } }
@media (prefers-reduced-motion: reduce) { .spinner { animation-duration: 3s; } }

.footer { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.5rem 1rem; padding: 0.625rem 0.875rem; border-top: 1px solid var(--_border); }
.pager { display: flex; flex-wrap: wrap; align-items: center; gap: 0.5rem; margin-left: auto; }
.pager label { display: inline-flex; align-items: center; gap: 0.5rem; margin-right: 0.5rem; }
.pager button { width: 2rem; height: 2rem; border: 1px solid var(--_border); }

.panel {
  position: fixed;
  inset: auto;
  margin: 0;
  box-sizing: border-box;
  width: 16rem;
  max-width: calc(100vw - 1rem);
  max-height: calc(100vh - 1rem);
  overflow: auto;
  padding: 0.875rem;
  border: 1px solid var(--_border);
  border-radius: 0.5rem;
  background: var(--_background);
  color: var(--_text);
  box-shadow: 0 0.5rem 1.5rem rgb(0 0 0 / 0.18);
}
.panel.range { width: 22rem; }
.panel > .sr-only { position: absolute; }
.panel h2 { margin: 0 0 0.6rem; font-size: inherit; }
.panel input:not([type="checkbox"]) { width: 100%; min-width: 0; }
.panel fieldset { margin: 0; padding: 0; border: 0; }
.panel .choice { display: flex; align-items: center; gap: 0.6rem; padding: 0.25rem 0; }
.panel .ends { display: grid; grid-template-columns: 1fr 1fr; gap: 0.5rem; }
.panel .ends label { display: flex; flex-direction: column; gap: 0.2rem; min-width: 0; color: var(--_muted); font-size: 0.8125rem; }
.panel .ends input { color: var(--_text); }
`;

let sheet: CSSStyleSheet | undefined;

export function stylesheet(): CSSStyleSheet {
  if (!sheet) {
    sheet = new CSSStyleSheet();
    sheet.replaceSync(CSS);
  }
  return sheet;
}
