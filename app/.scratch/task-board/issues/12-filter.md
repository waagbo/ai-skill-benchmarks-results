# 12: Filter

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member narrows the Board by text and Labels, and can still drag Cards while it is filtered.

**Blocked by:** 05 (Drag and drop), 08 (Labels)

**Status:** resolved

- [ ] `filter-text` matches title or description, ignoring case.
- [ ] The Board header has a chip per Label, in name order. Several selected Labels show Cards with any of them.
- [ ] With both text and Labels set, a Card must match both.
- [ ] The filter is not saved, and a Board opens unfiltered.
- [ ] A List's number of Cards is not affected by the filter.
- [ ] A Card dropped above a visible Card lands just before it. A Card dropped at the end of a List goes to the very bottom.
- [ ] Unit tests cover matching and dropping among hidden Cards.

## Answer

Implemented on branch `task-board`, commit 45389df.
