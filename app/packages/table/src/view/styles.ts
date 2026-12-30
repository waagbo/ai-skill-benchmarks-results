/* Colours are light-dark() pairs; an application replaces them with the custom properties. */
const base = `
:host {
  display: block;
  color-scheme: light dark;
  --_background: var(--data-table-background, light-dark(#ffffff, #161b22));
  --_header: var(--data-table-header-background, light-dark(#f6f7f9, #1d242d));
  --_nested: var(--data-table-nested-background, light-dark(#fafbfc, #12161c));
  --_text: var(--data-table-text, light-dark(#1b2330, #e6e9ee));
  --_muted: var(--data-table-muted-text, light-dark(#566072, #a3adbb));
  --_border: var(--data-table-border, light-dark(#dde1e7, #303945));
  --_accent: var(--data-table-accent, light-dark(#1f5cb8, #7fb0ff));
  --_row: var(--data-table-row-height, 40px);
  font-family: var(--data-table-font, Inter, system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif);
  font-size: var(--data-table-font-size, 14px);
  line-height: 1.4;
  text-align: left;
}

:host([hidden]) {
  display: none;
}

*,
*::before,
*::after {
  box-sizing: border-box;
}

.frame {
  display: flex;
  flex-direction: column;
  border: 1px solid var(--_border);
  border-radius: 10px;
  overflow: hidden;
  background: var(--_background);
  color: var(--_text);
}

.viewport {
  position: relative;
  overflow: auto;
  max-height: var(--data-table-max-height, 560px);
  overflow-anchor: none;
  /* What gets the focus is scrolled clear of the sticky headings. */
  scroll-padding-top: 41px;
}

table {
  width: 100%;
  table-layout: fixed;
  border-collapse: separate;
  border-spacing: 0;
}

th,
td {
  padding: 0 16px;
  border-bottom: 1px solid var(--_border);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  text-align: left;
}

th {
  font-weight: 600;
}

thead th,
thead td {
  height: 40px;
  background: var(--_header);
}

.viewport > table > thead > tr > * {
  position: sticky;
  top: 0;
  z-index: 1;
}

td {
  height: var(--_row);
}

.spacer td {
  padding: 0;
  border: 0;
}

.number {
  text-align: right;
  font-variant-numeric: tabular-nums;
}

.head {
  display: flex;
  align-items: center;
  gap: 8px;
}

.number .head {
  justify-content: flex-end;
}

button {
  font: inherit;
  color: inherit;
  cursor: pointer;
}

:focus-visible {
  outline: 2px solid var(--_accent);
  outline-offset: -2px;
}

.sort {
  display: flex;
  align-items: center;
  gap: 4px;
  min-width: 0;
  margin: 0 -2px;
  padding: 4px 2px;
  border: 0;
  border-radius: 4px;
  background: none;
  font-weight: inherit;
  user-select: none;
}

.heading {
  overflow: hidden;
  text-overflow: ellipsis;
}

.icon {
  flex: none;
  width: 14px;
  height: 14px;
  fill: currentColor;
}

.icon-sort {
  color: var(--_muted);
}

.icon-ascending,
.icon-descending {
  color: var(--_accent);
}

.order[data-order]::after {
  content: attr(data-order);
  color: var(--_accent);
  font-size: 11px;
}

.footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: 8px 16px;
  padding: 10px 12px;
  border-top: 1px solid var(--_border);
  margin-top: -1px;
}

.page-info {
  margin-right: auto;
}

.size {
  display: flex;
  align-items: center;
  gap: 4px;
}

select,
input {
  font: inherit;
  color: inherit;
  background: var(--_background);
  border: 1px solid var(--_border);
  border-radius: 6px;
}

select {
  height: 28px;
  padding: 0 4px;
}

.pages {
  display: flex;
  gap: 4px;
}

.page {
  width: 30px;
  height: 28px;
  padding: 0;
  border: 1px solid var(--_border);
  border-radius: 6px;
  background: var(--_background);
}

.page:disabled {
  cursor: default;
  opacity: 0.4;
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
  width: min(260px, 100%);
  height: 32px;
  padding: 0 10px;
}

.chips {
  display: contents;
  list-style: none;
}

.chip {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  max-width: 100%;
  height: 28px;
  padding: 0 6px 0 12px;
  border: 1px solid var(--_border);
  border-radius: 14px;
  background: var(--_header);
}

.chip span {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.remove {
  display: inline-flex;
  padding: 3px;
  border: 0;
  border-radius: 50%;
  background: none;
  color: var(--_muted);
}

.remove .icon {
  width: 12px;
  height: 12px;
}

.clear {
  padding: 4px 6px;
  border: 0;
  border-radius: 4px;
  background: none;
  color: var(--_accent);
}

input::placeholder {
  color: var(--_muted);
}

.states {
  position: sticky;
  left: 0;
}

.state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 150px;
  padding: 24px;
  text-align: center;
  color: var(--_muted);
}

.state p {
  margin: 0;
}

.state .title {
  color: var(--_text);
  font-weight: 600;
}

.retry {
  padding: 4px 12px;
  border: 1px solid var(--_border);
  border-radius: 6px;
  background: var(--_header);
  color: var(--_text);
}

.spinner {
  width: 20px;
  height: 20px;
  border: 2px solid var(--_border);
  border-top-color: var(--_accent);
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(1turn);
  }
}

.live {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
}

.filter {
  display: inline-flex;
  flex: none;
  padding: 4px;
  border: 0;
  border-radius: 4px;
  background: none;
  color: var(--_muted);
}

.filter[aria-expanded='true'] {
  background: var(--_border);
}

.filter[data-active],
.filter[aria-expanded='true'] {
  color: var(--_accent);
}

.filter-panel {
  position: fixed;
  inset: auto;
  margin: 0;
  width: max-content;
  min-width: 230px;
  max-width: calc(100vw - 16px);
  max-height: calc(100vh - 16px);
  overflow: auto;
  padding: 14px 16px;
  border: 1px solid var(--_border);
  border-radius: 8px;
  background: var(--_background);
  color: var(--_text);
  box-shadow: 0 8px 24px rgb(0 0 0 / 18%);
  font-weight: 400;
}

.filter-panel .title {
  margin: 0 0 8px;
  font-weight: 600;
}

.filter-panel input:not([type='checkbox']) {
  height: 32px;
  width: 100%;
  padding: 0 10px;
}

.choices {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.choices label {
  display: flex;
  align-items: center;
  gap: 10px;
}

.choices input {
  width: 15px;
  height: 15px;
  margin: 0;
  accent-color: var(--_accent);
}

.range {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
}

.range label {
  display: flex;
  flex-direction: column;
  gap: 2px;
  width: 150px;
  color: var(--_muted);
  font-size: 0.9em;
}

.range input {
  font-size: 14px;
}

.open-cell {
  padding-left: 12px;
  padding-right: 0;
}

.open {
  display: inline-flex;
  padding: 4px;
  border: 0;
  border-radius: 4px;
  background: none;
  color: var(--_muted);
}

.detail > td {
  padding: 12px 12px 12px 40px;
  overflow: visible;
  white-space: normal;
  background: var(--_nested);
}

.nested {
  overflow-x: auto;
  border: 1px solid var(--_border);
  border-radius: 8px;
  background: var(--_background);
}

.nested table {
  table-layout: auto;
}

.nested thead th,
.nested thead td,
.nested td:not([colspan]) {
  height: 34px;
}

.nested tbody tr:last-child > td {
  border-bottom: 0;
}

.nested .open-cell {
  width: 52px;
}

.dot {
  display: inline-block;
  width: 8px;
  height: 8px;
  margin-right: 8px;
  border-radius: 50%;
  background: var(--_muted);
  vertical-align: 1px;
}
`;

let sheet: CSSStyleSheet | undefined;

/** One style sheet for all tables. Built on first use, so that importing needs no DOM. */
export function styleSheet(): CSSStyleSheet {
  if (!sheet) {
    sheet = new CSSStyleSheet();
    sheet.replaceSync(base);
  }
  return sheet;
}
