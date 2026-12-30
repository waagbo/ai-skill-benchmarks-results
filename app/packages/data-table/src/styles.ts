const css = /* css */ `
:host {
  --_text: var(--data-table-text, #1b2430);
  --_muted: var(--data-table-muted, #5b6675);
  --_background: var(--data-table-background, #fff);
  --_surface: var(--data-table-header-background, #f5f7f9);
  --_nested: var(--data-table-nested-background, #fafbfc);
  --_border: var(--data-table-border, #dde2e8);
  --_accent: var(--data-table-accent, #1d5fbf);
  --_radius: var(--data-table-radius, 8px);
  display: block;
  color: var(--_text);
  font-family: var(--data-table-font, Inter, system-ui, -apple-system, "Segoe UI", Roboto, sans-serif);
  font-size: var(--data-table-font-size, 14px);
  font-weight: 400;
  line-height: 1.4;
  text-align: left;
  letter-spacing: normal;
  white-space: normal;
}
:host([hidden]), [hidden] { display: none !important; }
* { box-sizing: border-box; }

.root {
  border: 1px solid var(--_border);
  border-radius: var(--_radius);
  background: var(--_background);
}
.preferred-width { height: 0; overflow: hidden; line-height: 0; }
.preferred-width i { display: inline-block; width: var(--piece, 0); }

button, input, select { font: inherit; color: inherit; margin: 0; }
button { cursor: pointer; }
button:disabled { cursor: default; }
:focus-visible { outline: 2px solid var(--_accent); outline-offset: 1px; }

input[type="search"], input[type="text"], input[type="number"], input[type="date"], select {
  height: 32px;
  padding: 0 8px;
  border: 1px solid var(--_border);
  border-radius: 6px;
  background: var(--_background);
}
input:focus-visible, select:focus-visible { outline-offset: -1px; }

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
}

.icon { width: 14px; height: 14px; flex: none; fill: currentColor; }
.icon.outlined { fill: none; stroke: currentColor; stroke-width: 2; stroke-linecap: round; stroke-linejoin: round; }

/* Above the table */

.toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  padding: 12px;
  border-bottom: 1px solid var(--_border);
}
input.search { width: 260px; max-width: 100%; padding: 0 10px; }
.chips { display: contents; list-style: none; margin: 0; padding: 0; }
.chip {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 28px;
  padding: 2px 10px;
  border: 1px solid var(--_border);
  border-radius: 14px;
  background: var(--_surface);
  text-align: left;
}
.chip .icon { width: 12px; height: 12px; color: var(--_muted); }
.chip:hover { border-color: var(--_muted); }
.link { border: 0; padding: 4px; background: none; color: var(--_accent); }
.link:hover { text-decoration: underline; }

/* The table */

.viewport {
  position: relative;
  overflow: auto;
  max-height: var(--data-table-height, 560px);
  overflow-anchor: none;
  scroll-padding-top: 40px;
  /* The width comes from outside, so the columns never push a flex or grid parent apart. */
  contain: inline-size;
}
.viewport:focus-visible { outline-offset: -2px; }

table { width: 100%; border-collapse: separate; border-spacing: 0; text-align: left; }
table.main { table-layout: fixed; }

th, td {
  height: var(--data-table-row-height, 40px);
  padding: 0 12px;
  border-bottom: 1px solid var(--_border);
  text-align: left;
  font-weight: 400;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  vertical-align: middle;
}
thead th { background: var(--_surface); font-weight: 600; cursor: pointer; user-select: none; }
thead th.open-cell { cursor: default; }
table.main > thead > tr > th { position: sticky; top: 0; z-index: 1; }
.number { text-align: right; font-variant-numeric: tabular-nums; }

.open-cell { width: 40px; padding: 0 0 0 6px; text-overflow: clip; }
.open {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 28px;
  height: min(28px, max(16px, calc(var(--data-table-row-height, 40px) - 8px)));
  padding: 0;
  border: 0;
  border-radius: 6px;
  background: none;
  color: var(--_muted);
}
.open:hover { background: var(--_surface); color: var(--_text); }

.heading { display: inline-flex; align-items: center; gap: 8px; max-width: 100%; vertical-align: middle; }
.sort, .filter {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 0;
  border-radius: 4px;
  background: none;
  font-weight: inherit;
}
.sort { min-width: 0; padding: 4px 0; }
.sort span { overflow: hidden; text-overflow: ellipsis; }
.sort .icon { color: var(--_muted); }
th[aria-sort] .sort .icon { color: var(--_accent); }
.filter { justify-content: center; width: 24px; height: 24px; padding: 0; color: var(--_muted); flex: none; }
.filter:hover, .filter[aria-expanded="true"] { background: var(--_border); }
.filter.active { color: var(--_accent); }

.dot {
  display: inline-block;
  width: 8px;
  height: 8px;
  margin-right: 6px;
  border-radius: 50%;
  background: var(--_muted);
  forced-color-adjust: none;
}

tr.spacer > td { height: 0; padding: 0; border: 0; }

/* Nested tables */

tr.detail > td {
  height: auto;
  padding: 12px 12px 12px 40px;
  background: var(--_nested);
  overflow: visible;
  white-space: normal;
}
.detail-box {
  overflow-x: auto;
  border: 1px solid var(--_border);
  border-radius: var(--_radius);
  background: var(--_background);
}
table.nested th, table.nested td { height: var(--data-table-nested-row-height, 34px); }
table.nested .open { height: min(28px, max(16px, calc(var(--data-table-nested-row-height, 34px) - 8px))); }
table.nested > tbody > tr:last-child > td,
table.nested > tbody > tr:last-child > th { border-bottom: 0; }
table.nested tr.detail > td { border-bottom: 1px solid var(--_border); }
table.nested > tbody > tr.detail:last-child > td { border-bottom: 0; }

/* States */

.state {
  position: sticky;
  left: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 200px;
  padding: 24px;
  text-align: center;
}
.state p { margin: 0; color: var(--_muted); }
.state .title { color: var(--_text); font-weight: 600; }
.retry { min-height: 32px; padding: 4px 14px; border: 1px solid var(--_border); border-radius: 6px; background: var(--_surface); }
.retry:hover { border-color: var(--_muted); }

/* Appears after a moment, so that a fast answer does not make a spinner flash. */
.state.loading > * { animation: appear 0.2s 0.15s both; }
.spinner {
  width: 24px;
  height: 24px;
  border: 3px solid var(--_border);
  border-top-color: var(--_accent);
  border-radius: 50%;
}
.state.loading > .spinner { animation: appear 0.2s 0.15s both, spin 0.9s linear infinite; }
@keyframes appear { from { opacity: 0; } to { opacity: 1; } }
@keyframes spin { to { transform: rotate(360deg); } }
@media (prefers-reduced-motion: reduce) {
  .state.loading > .spinner { animation: appear 0.2s 0.15s both, spin 3s linear infinite; }
}

/* Below the table */

.footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  min-height: 52px;
  padding: 10px 12px;
  border-top: 1px solid var(--_border);
}
.viewport + .footer { margin-top: -1px; }
.page-info { font-variant-numeric: tabular-nums; }
.pager { display: flex; flex-wrap: wrap; align-items: center; gap: 16px; margin-left: auto; }
.pager label { display: inline-flex; align-items: center; gap: 8px; }
.pager select { height: 30px; min-width: 58px; }
.buttons { display: flex; gap: 4px; }
.buttons button {
  width: 32px;
  height: 30px;
  padding: 0;
  border: 1px solid var(--_border);
  border-radius: 6px;
  background: var(--_background);
}
.buttons button:hover:not(:disabled) { background: var(--_surface); }
.buttons button:disabled { opacity: 0.4; }

/* The filter of a column */

.panel {
  position: fixed;
  inset: auto;
  z-index: 10;
  width: max-content;
  min-width: 220px;
  max-width: calc(100vw - 16px);
  max-height: calc(100vh - 16px);
  margin: 0;
  padding: 12px;
  overflow: auto;
  border: 1px solid var(--_border);
  border-radius: var(--_radius);
  background: var(--_background);
  color: var(--_text);
  box-shadow: 0 8px 24px rgb(15 23 42 / 14%);
}
.panel h2 { margin: 0 0 8px; font-size: inherit; font-weight: 600; }
.panel input[type="text"] { width: 220px; }
.range { display: flex; gap: 8px; }
.range label { display: flex; flex-direction: column; gap: 2px; color: var(--_muted); font-size: 0.9em; }
.range input { width: 144px; color: var(--_text); font-size: 14px; }
.choices { display: flex; flex-direction: column; margin: 0; padding: 0; border: 0; min-width: 0; }
.choice { display: flex; align-items: center; gap: 10px; min-height: 28px; cursor: pointer; }
.choice input { width: 16px; height: 16px; margin: 0; accent-color: var(--_accent); }
`;

let sheet: CSSStyleSheet | undefined;

export function styleSheet(): CSSStyleSheet {
  if (!sheet) {
    sheet = new CSSStyleSheet();
    sheet.replaceSync(css);
  }
  return sheet;
}
