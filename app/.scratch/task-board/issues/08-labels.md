# 08: Labels

Spec: `.scratch/task-board/spec.md`

**What to build:** A Member puts Labels on a Card and takes them off, adds new Labels to the Board and renames them. Cards show their Labels with name and colour. Seeding only fills an empty database, so reset the local database to see new seed data.

**Blocked by:** 04 (Cards and the Card dialog)

**Status:** resolved

- [ ] A new Board starts with Content, Design, Development, Marketing and Research, in the colours of the screenshots.
- [ ] "Add a label" opens a picker where Labels are ticked on and off, added and renamed.
- [ ] Ticking a Label on or off waits for Save. Adding or renaming one takes effect at once, even if the dialog is then cancelled.
- [ ] A new Label takes one of the five colours. There are no custom colours, colour changes or deletion.
- [ ] A name can't be empty, longer than 200 characters or already used on the Board, ignoring case.
- [ ] Cards show Labels in the order they were put on, always with the name.
- [ ] A Label is reachable only through its own Board.
- [ ] The seeded Cards carry the Labels listed in `TASK.md`.
- [ ] API and unit tests cover labelling a Card, adding, renaming and taken names.

## Answer

Implemented on branch `task-board`, commit aa83298.
