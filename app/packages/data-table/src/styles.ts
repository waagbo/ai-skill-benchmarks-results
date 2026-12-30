export const styles = `
:host {
  --_color: var(--data-table-color, #1c2330);
  --_muted: var(--data-table-muted-color, #5b6575);
  --_background: var(--data-table-background, #fff);
  --_header: var(--data-table-header-background, #f6f7f9);
  --_nested: var(--data-table-nested-background, #f9fafb);
  --_border: var(--data-table-border-color, #dfe3e8);
  --_accent: var(--data-table-accent-color, #1a5fc4);
  --_radius: var(--data-table-radius, 8px);
  --_row: var(--data-table-row-height, 40px);
  display: flex;
  flex-direction: column;
  min-width: 0;
  min-height: 0;
  max-height: var(--data-table-max-height, 40rem);
  color: var(--_color);
  font-family: var(--data-table-font-family, Inter, system-ui, -apple-system, "Segoe UI", Roboto, sans-serif);
  font-size: var(--data-table-font-size, 14px);
  line-height: 1.4;
  text-align: left;
}
:host([hidden]) { display: none; }
*, *::before, *::after { box-sizing: border-box; }

.card {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-height: 0;
  overflow: hidden;
  background: var(--_background);
  border: 1px solid var(--_border);
  border-radius: var(--_radius);
}

button, input, select { font: inherit; color: inherit; }
button { cursor: pointer; }
button:disabled { cursor: default; }
:focus-visible { outline: 2px solid var(--_accent); outline-offset: 1px; }
.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  margin: -1px;
  padding: 0;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
}

.toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  padding: 12px;
  border-bottom: 1px solid var(--_border);
}
.search {
  width: 260px;
  max-width: 100%;
  height: 32px;
  padding: 0 10px;
  background: var(--_background);
  border: 1px solid var(--_border);
  border-radius: 6px;
}
.chips { display: flex; flex-wrap: wrap; gap: 8px; min-width: 0; max-height: 104px; padding: 2px; margin: -2px; overflow-y: auto; }
.chips:empty { display: none; }
.chip {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  max-width: 100%;
  height: 28px;
  padding: 0 4px 0 10px;
  background: var(--_header);
  border: 1px solid var(--_border);
  border-radius: 999px;
}
.chip span { overflow: hidden; white-space: nowrap; text-overflow: ellipsis; }
.chip button {
  display: inline-grid;
  place-items: center;
  flex: none;
  width: 22px;
  height: 22px;
  padding: 0;
  color: var(--_muted);
  background: none;
  border: 0;
  border-radius: 50%;
}
.chip button:hover { color: var(--_color); }
.clear { padding: 4px 6px; color: var(--_accent); background: none; border: 0; border-radius: 4px; }
.clear:hover { text-decoration: underline; }
.clear[hidden] { display: none; }

.scroller {
  position: relative;
  flex: 1 1 auto;
  min-height: 0;
  overflow: auto;
  overflow-anchor: none;
  scroll-padding-top: calc(var(--_row) + 2px);
}
.scroller:focus-visible { outline-offset: -2px; }

table { width: 100%; border-collapse: separate; border-spacing: 0; }
th, td {
  height: var(--_row);
  padding: 0 12px;
  text-align: left;
  white-space: nowrap;
  vertical-align: middle;
  border-bottom: 1px solid var(--_border);
}
tbody th { font-weight: inherit; }
.number { text-align: right; font-variant-numeric: tabular-nums; }
thead th { font-weight: 600; background: var(--_header); }
.scroller > table > thead th { position: sticky; top: 0; z-index: 1; }
.open-column { width: 40px; padding: 0 0 0 6px; }
.sizer { visibility: collapse; }
.sizer td { height: 0; border: 0; }
.sizer td::after { content: attr(data-size); }
.sizer .badge::after { padding-left: 16px; }
.spacer td { padding: 0; border: 0; }

.heading { display: flex; align-items: center; gap: 6px; }
.number .heading { justify-content: flex-end; }
.sort, .filter, .open {
  display: inline-flex;
  align-items: center;
  background: none;
  border: 0;
  border-radius: 4px;
}
.sort { gap: 6px; padding: 2px; margin: 0 -2px; font-weight: inherit; }
.filter { justify-content: center; width: 24px; height: 24px; padding: 0; }
.filter:hover, .filter[aria-expanded="true"], .open:hover { background: var(--_border); }
.icon { flex: none; width: 12px; height: 12px; fill: var(--_muted); }
.icon.stroked { fill: none; stroke: currentColor; stroke-width: 1.8; }
th[aria-sort] .sort .icon, .filter.active .icon { fill: var(--_accent); }
.open { justify-content: center; width: 28px; height: min(28px, var(--_row) - 4px); padding: 0; color: var(--_muted); }
.frame .open { height: 28px; }

.dot { display: inline-block; width: 8px; height: 8px; margin-right: 8px; vertical-align: 1px; border-radius: 50%; }

.detail > td { padding: 0; background: var(--_nested); }
.nested { padding: 12px 12px 12px 40px; }
.frame { overflow: hidden; background: var(--_background); border: 1px solid var(--_border); border-radius: 6px; }
.frame th, .frame td { height: 34px; }
.frame .detail > td { height: 0; }
.frame > table > tbody > tr:last-child > * { border-bottom: 0; }

.state {
  position: sticky;
  left: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 190px;
  padding: 24px;
  text-align: center;
  color: var(--_muted);
}
.state[hidden] { display: none; }
.state strong { color: var(--_color); }
.state button { padding: 5px 14px; margin-top: 4px; background: var(--_header); border: 1px solid var(--_border); border-radius: 6px; }
.spinner {
  width: 24px;
  height: 24px;
  border: 3px solid var(--_border);
  border-top-color: var(--_accent);
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
}
@keyframes spin { to { transform: rotate(360deg); } }
@media (prefers-reduced-motion: reduce) { .spinner { animation-duration: 4s; } }

.footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px 16px;
  padding: 10px 12px;
  border-top: 1px solid var(--_border);
}
.info { min-height: 1.4em; margin: 0; }
.controls { display: flex; flex-wrap: wrap; align-items: center; gap: 8px 16px; margin-left: auto; }
.size { display: inline-flex; align-items: center; gap: 8px; }
.size select {
  height: 30px;
  padding: 0 6px 0 10px;
  background: var(--_background);
  border: 1px solid var(--_border);
  border-radius: 6px;
}
.pager { display: inline-flex; gap: 6px; }
.pager button {
  width: 32px;
  height: 30px;
  padding: 0;
  background: var(--_background);
  border: 1px solid var(--_border);
  border-radius: 6px;
}
.pager button:hover:not(:disabled) { background: var(--_header); }
.pager button:disabled { opacity: 0.4; }

.panel {
  position: fixed;
  inset: auto;
  width: max-content;
  min-width: 200px;
  max-width: calc(100vw - 16px);
  max-height: calc(100vh - 16px);
  margin: 0;
  padding: 12px;
  overflow: auto;
  color: var(--_color);
  font-weight: 400;
  background: var(--_background);
  border: 1px solid var(--_border);
  border-radius: var(--_radius);
  box-shadow: 0 8px 24px rgb(16 24 40 / 0.14);
}
.panel-title { margin: 0 0 8px; font-weight: 600; }
.panel input:not([type="checkbox"]) {
  height: 32px;
  padding: 0 8px;
  background: var(--_background);
  border: 1px solid var(--_border);
  border-radius: 6px;
}
.panel input[type="text"] { width: 220px; }
.choices { display: flex; flex-direction: column; gap: 2px; min-width: 180px; }
.choices label { display: flex; align-items: center; gap: 8px; min-height: 26px; cursor: pointer; }
.choices input { width: 14px; height: 14px; margin: 0; accent-color: var(--_accent); }
.range { display: flex; flex-wrap: wrap; gap: 8px; }
.range label { display: flex; flex-direction: column; gap: 4px; font-size: 0.93em; color: var(--_muted); }
.range input { width: 150px; color: var(--_color); }
`;
