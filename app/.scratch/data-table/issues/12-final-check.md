# 12: Final check against TASK.md

Part of the [Data table spec](../spec.md).

**What to build:** The finished demo site and packages are confirmed against `TASK.md` as a whole, and what fails is fixed.

**Blocked by:** 11

**Status:** ready-for-human

- [x] From a clean clone, `npm ci`, `npm run build` and `npm start` are all it takes, and nothing built shows up as a change to commit.
- [x] Every address and `data-testid` in the verification contract holds, in all three demos and both sources.
- [x] All speed limits are met in all three demos.
- [ ] Every action works without a mouse, and names and announcements make sense to a screen reader.
- [x] Every part of the table works in light, dark and a non-English **Format language**.
- [ ] It works in Chrome, Edge and Firefox, and in WebKit in place of Safari where Safari cannot run.
- [x] Both packages, installed from their built files into new applications, work.
- [x] All unit and browser tests pass.
- [x] The final message says where and why anything differs from the technology in `TASK.md`.

## Comments

Checked on Ubuntu 24.04, arm64, Node 22, .NET SDK 10.0.116. Status stays `ready-for-agent` for the two unticked criteria.

**Unticked**
- Screen reader: none can run here. Every action was done by keyboard in all three demos and in Chromium, Firefox and WebKit (dates only in the first two, see below), and names and live-region texts were read from the browser. Nobody has listened to them.
- Edge: it has no build for Linux on arm64. All browser tests pass in Chrome 159 and in Playwright's Chromium and Firefox. In WebKit one is skipped: this build takes no date typed into a date field, on a bare page either. Safari itself was not run.

**Fixed**
- Column widths moved with a Server source when later rows were wider. The columns now keep the widths of the first rows, with room for every Choice, any date and a number a digit longer. Longer text wraps.
- Column widths moved by a few pixels, with both sources, when a classic scrollbar went away. Its room is now always kept.
- At 720 px the paging was below the window. The demo pages now lower the table in a low window. The component's default stays 35rem.
- The test of the arrow and page keys failed most of the time in WebKit: it pressed the next key while the rows were still scrolling.

**Verified**
- Clean clone with empty npm and NuGet caches: `npm ci`, `npm run build`, `npm start`; nothing to commit afterwards.
- 22 unit tests and 157 browser tests, the latter three times over in Chromium, Firefox and WebKit. A separate script checked the verification contract in all demos and sources.
- Speed: worst 33 ms (limits 200 to 500 ms), and under 140 ms with the CPU slowed six times.
- Light, dark and `nb-NO`/`de-DE`. The native date fields in a filter follow the browser's language, not the **Format language**.
- Packages: a new Vite React app and a new Blazor WebAssembly app (development and published) installed the built files; the plain HTML steps of the documentation were followed too.

**Differences from the technology in `TASK.md`:** none. The component is strict TypeScript; the Blazor package's glue module and the demo page scripts are plain JavaScript.

### After the code review

The review's findings are fixed. 22 unit tests and 180 browser tests pass in Chromium and Firefox; WebKit passes all but the three that type a date, which it skips. (The last commit of the fixes was rechecked in Firefox and WebKit with the filter, sorting and nested table tests only.) This replaces the line above about `ready-for-agent`: what is left needs a person. The port is now `DATA_TABLE_PORT`, and the demos' request count and Reload button need `&testControls`.

**A person still has to check the two unticked criteria.** Start with `npm ci`, `npm run build`, `npm start`; the demos are `/demo/html`, `/demo/react` and `/demo/blazor`, each also with `?source=server`.

1. **Screen reader**: NVDA or JAWS on Windows, or VoiceOver on macOS. Listen for:
   - [ ] Each heading is read as its column's name. A sort button gives direction and place ("Total, sorted descending, 1 of 2 in the sort order"), and a change is announced ("Sorted by …"), in a Nested table with its name.
   - [ ] A filter button is "Filter Total", with "(active)" when filtering. Its panel is a dialog of that name, and Escape returns to the button. Removing an Active filter leaves focus on something that is announced.
   - [ ] "Loading", "Nothing found", "The rows could not be loaded" and "Rows loaded" are announced, and the page info ("1–25 of 10,000") after paging and filtering. For the error, stop the server with `?source=server` open and change page.
   - [ ] After "Try again" focus is on the region "Rows", and what follows is still heard.
   - [ ] An open button is "Details of Order ORD-00001", and the Nested table under it is named after the order.
   - [ ] With "All" rows per page, a row's number and the total are still given after scrolling far down.
2. **Edge** (no build for Linux on arm64):
   - [ ] In all three demos, both sources: search, sort with Shift, each kind of filter including a typed date, paging including "All", and two levels of Nested tables. Or run the browser tests with `channel: 'msedge'` under `use` in `playwright.config.ts`.
3. **Safari** on a Mac (only Playwright's WebKit has run). Turn on "Press Tab to highlight each item on a webpage" first.
   - [ ] The same round as for Edge.
   - [ ] Type a date into From and into To: no automated test could do this in WebKit.
   - [ ] Shift+Enter and Shift+Space on a sort button add to the Sort order.
