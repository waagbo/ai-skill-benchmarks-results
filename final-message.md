The data table spec is built on branch `data-table` (`2262f0e`). Tickets 01–11 are resolved, but **12 (final check) is `ready-for-human`** because some checks couldn't run here. `main` is untouched and no PR was opened.

On the final commit, a clean clone builds, 22 unit and 180 browser tests pass, and the speed limits hold on this machine (not an "ordinary laptop"). Firefox and WebKit also pass, apart from three date-typing tests WebKit skips. After the last change to the component, only the filter, sorting and nested-table tests were rerun in those two. Nothing differs from the technology in `TASK.md`.

To try it: `npm ci && npm run build && npm start`, then open `http://localhost:5090`.

**For you to check** (listed in `.scratch/data-table/issues/12-final-check.md`):
- Names and announcements with a real screen reader.
- Edge, which has no build for this machine.
- Safari, especially typing into the date filters.

**Behaviour you might want different:**
- With a server source, long text wraps instead of widening its column.
- The date filter fields follow the browser's language, not the Format language.
- Closing a row forgets what was open and sorted inside it.
- Clicking another control closes a filter panel and leaves focus on that control, not on the filter button.
- When all paging buttons become disabled, focus moves to "Rows per page", where arrow keys can change the page size.
- The documentation's install steps show the path to `artifacts/` on the machine that built the site, since the packages aren't published.

**Code review:** all nine spec findings and the glossary wording are fixed, with two limits:
- Browser and server sources can still differ on characters newer than the server's Unicode tables.
- A half-typed date still resets if that column's own definition changes.

I left some judgement calls on code structure, such as the scattered branching on column type. The demos' Reload button and request counter now appear only with `&testControls` in the address.

The spec, tickets, glossary, `CLAUDE.md` and `docs/` were untracked, so I committed them on `data-table`. I left that branch checked out, because those files would disappear from the folder on `main`. The agent worktrees are removed; the merged ticket branches are still there.
