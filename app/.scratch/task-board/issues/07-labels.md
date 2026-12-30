# 07: Labels

**What to build:** Each Board has its own Labels, starting with the five from the design. Cards show their Labels by name and colour. In the card dialog a Member puts Labels on a Card and takes them off, adds a new Label in one of the set colours, and renames a Label. Part of the task-board spec.

**Blocked by:** 04

**Status:** resolved

- [ ] A new Board has Content, Design, Development, Marketing and Research in the colours of the screenshots
- [ ] A Card shows each of its Labels with name and colour, in the order they were put on it
- [ ] Putting a Label on a Card or taking it off applies on Save and changes the Card's version
- [ ] A Member can add a Label with a name and one of the five colours, and no other colour
- [ ] A Member can rename a Label, and every Card with it shows the new name
- [ ] Two Labels on a Board cannot have the same name, ignoring case
- [ ] Adding or renaming a Label is saved at once and survives Cancel
- [ ] Renaming a Label does not change any Card's version
- [ ] A non-Member cannot see or change the Labels
- [ ] The seed puts the Labels on the Cards as in `TASK.md`
- [ ] Unit tests cover Label name uniqueness, and integration tests cover adding, renaming and putting on Cards

## Comments

Resolved on branch `task-board`.
