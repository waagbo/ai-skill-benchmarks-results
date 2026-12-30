/**
 * The styles of the shadow root. A page changes the look with the custom properties
 * `--data-table-*`, which the documentation page lists.
 */
export const styles = `
:host {
  --_text: var(--data-table-text, #1c2430);
  --_muted: var(--data-table-muted, #5b6675);
  --_background: var(--data-table-background, #ffffff);
  --_header: var(--data-table-header-background, #f6f8fa);
  --_nested: var(--data-table-nested-background, #fafbfc);
  --_border: var(--data-table-border, #dde1e7);
  --_accent: var(--data-table-accent, #1a5cc0);
  --_radius: var(--data-table-radius, 8px);
  display: block;
  position: relative;
  color: var(--_text);
  font: var(--data-table-font, 14px/1.4 Inter, system-ui, -apple-system, "Segoe UI", Roboto, sans-serif);
  text-align: left;
}
:host([hidden]), [hidden] { display: none !important; }
* { box-sizing: border-box; }
.sr-only {
  position: absolute; width: 1px; height: 1px; overflow: hidden;
  clip-path: inset(50%); white-space: nowrap;
}
button, input, select { font: inherit; color: inherit; }
button { cursor: pointer; }
button:disabled { cursor: default; }
:focus-visible { outline: 2px solid var(--_accent); outline-offset: 1px; }

.frame {
  position: relative;
  background: var(--_background);
  border: 1px solid var(--_border);
  border-radius: var(--_radius);
}
.toolbar {
  display: flex; flex-wrap: wrap; align-items: center; gap: 8px;
  padding: 12px; border-bottom: 1px solid var(--_border);
}
input:not([type="checkbox"]) {
  height: 32px; padding: 0 10px; background: var(--_background);
  border: 1px solid var(--_border); border-radius: 6px;
}
.search { width: 260px; max-width: 100%; }
.chips { display: flex; flex-wrap: wrap; gap: 8px; margin: 0; padding: 0; list-style: none; }
.chip {
  display: flex; align-items: center; gap: 4px; padding: 2px 4px 2px 10px;
  background: var(--_header); border: 1px solid var(--_border); border-radius: 999px;
}
.remove {
  min-width: 24px; height: 24px; padding: 0; background: none; border: 0;
  border-radius: 999px; color: var(--_muted); font-size: 16px; line-height: 1;
}
.link { padding: 4px 6px; background: none; border: 0; color: var(--_accent); }

/* Positioned, so that the hidden texts for screen readers stay inside the scrolled area. */
.scroll {
  position: relative; display: flex; flex-direction: column;
  max-height: var(--data-table-height, 560px);
  overflow: auto; overflow-anchor: none; scroll-padding-top: 42px;
}
.scroll:focus-visible { outline-offset: -2px; }
table { flex: none; width: 100%; border-collapse: separate; border-spacing: 0; }
th, td {
  height: 40px; padding: 0 16px; text-align: left; vertical-align: middle;
  font-weight: normal; white-space: nowrap; border-bottom: 1px solid var(--_border);
}
thead th { font-weight: 600; background: var(--_header); cursor: pointer; }
thead th.expander { cursor: default; }
.main > thead th { position: sticky; top: 0; z-index: 1; }
.number { text-align: right; font-variant-numeric: tabular-nums; }
.head { display: flex; align-items: center; gap: 6px; }
.number .head { justify-content: flex-end; }
.expander { width: 36px; padding: 0 0 0 8px; }

.sort, .filter, .open {
  display: inline-flex; align-items: center; justify-content: center; gap: 4px;
  min-width: 24px; min-height: 24px; padding: 0; background: none; border: 0; border-radius: 4px;
}
.sort { font-weight: 600; }
.filter:hover, .filter[aria-expanded="true"] { background: var(--_border); }
.open { width: 28px; height: 28px; color: var(--_muted); }
.icon { flex: none; width: 14px; height: 14px; fill: var(--_muted); }
.icon-asc, .icon-desc, .filter.active .icon { fill: var(--_accent); }

.status { display: inline-flex; align-items: center; gap: 7px; }
.dot { width: 8px; height: 8px; border-radius: 50%; background: var(--data-table-grey, #8a94a3); }
.dot.purple { background: var(--data-table-purple, #8b5cf6); }
.dot.blue { background: var(--data-table-blue, #2f7de1); }
.dot.green { background: var(--data-table-green, #1f9d61); }
.dot.orange { background: var(--data-table-orange, #e2632a); }
.dot.red { background: var(--data-table-red, #d03b4c); }

.detail > td {
  padding: 12px 12px 12px 40px; background: var(--_nested); white-space: normal;
}
.nest {
  position: relative; overflow-x: auto; background: var(--_background);
  border: 1px solid var(--_border); border-radius: 6px;
}
.nest th, .nest td { height: 34px; }
.nest > table > tbody > tr:last-child > * { border-bottom: 0; }
.nest > table > tbody > .detail > td { padding-left: 40px; }

.spacer > td { height: 0; padding: 0; border: 0; }
.sizer > * {
  height: 0; padding-top: 0; padding-bottom: 0; border: 0;
  line-height: 0; visibility: hidden;
}
.sizer .dot { height: 0; }

.state {
  flex: 1; display: flex; flex-direction: column; align-items: center; justify-content: center;
  gap: 8px; min-height: 160px; padding: 24px; text-align: center; color: var(--_muted);
}
.state strong { color: var(--_text); }
.spinner {
  width: 20px; height: 20px; border-radius: 50%;
  border: 2px solid var(--_border); border-top-color: var(--_accent);
  animation: spin 0.8s linear infinite;
}
@keyframes spin { to { transform: rotate(360deg); } }
@media (prefers-reduced-motion: reduce) { .spinner { animation-duration: 3s; } }
.button, .step {
  height: 32px; background: var(--_header); border: 1px solid var(--_border); border-radius: 6px;
}
.button { padding: 0 12px; color: var(--_text); }

.footer {
  display: flex; flex-wrap: wrap; align-items: center; gap: 8px 16px;
  padding: 9px 12px; border-top: 1px solid var(--_border);
}
.page-info { margin-right: auto; font-variant-numeric: tabular-nums; }
.page-size { display: flex; align-items: center; gap: 8px; }
.page-size select {
  height: 32px; padding: 0 6px; background: var(--_background);
  border: 1px solid var(--_border); border-radius: 6px;
}
.steps { display: flex; gap: 6px; }
.step { width: 32px; background: var(--_background); }
.step:disabled { opacity: 0.4; }

.panel {
  position: absolute; z-index: 3; min-width: 220px; max-width: calc(100% - 16px); padding: 12px 16px;
  background: var(--_background); border: 1px solid var(--_border); border-radius: 8px;
  box-shadow: 0 8px 24px rgb(16 24 40 / 14%);
}
.panel-title { margin-bottom: 8px; font-weight: 600; }
.panel fieldset { margin: 0; padding: 0; border: 0; }
.panel input[type="text"] { width: 100%; min-width: 220px; }
.choice { display: flex; align-items: center; gap: 10px; min-height: 28px; cursor: pointer; }
.choice input { width: 16px; height: 16px; margin: 0; accent-color: var(--_accent); }
.range { display: flex; flex-wrap: wrap; gap: 10px; }
.end { display: flex; flex-direction: column; gap: 4px; font-size: 13px; color: var(--_muted); }
.end input { width: 160px; color: var(--_text); font-size: 14px; }
`;
