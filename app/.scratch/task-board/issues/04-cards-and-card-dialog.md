# 04: Cards and the card dialog

**What to build:** Members add a Card to a List, open it, edit its title and description, move it with the List field, and save or cancel. A Save based on an outdated Card is refused.

**Blocked by:** 03

**Status:** resolved

- [x] Seed data includes the eight Cards with their titles
- [x] List headers show the Card count
- [x] Nothing on the Card is stored until Save; Cancel discards all edits
- [x] A Card moved with the List field goes to the bottom of the new List
- [x] Save is refused if the Card was edited or moved to another List since it was opened; the User keeps their edits on screen until they choose to reload
- [x] Reordering within a List does not count as a change
- [x] The `data-testid` and `data-card-title` attributes for Cards and the dialog are present, except remove (ticket 12)
- [x] Unit tests cover moving and stale-Save detection; an integration test covers a refused stale Save
