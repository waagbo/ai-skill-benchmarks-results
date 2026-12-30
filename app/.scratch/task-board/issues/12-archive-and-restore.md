# 12: Archive and restore

**What to build:** Removing a Card archives it. Members see the Board's Archived cards and restore them.

**Blocked by:** 04

**Status:** resolved

- [x] "Remove card" (`card-dialog-remove`) archives at once, without confirmation, and discards unsaved edits
- [x] A restored Card returns to the bottom of its old List with all its fields
- [x] If that List is gone, the Member chooses one
- [x] An earlier-opened dialog cannot Save over an Archived card
- [x] No Card is ever deleted (ADR-0002); persistence is covered by a test
