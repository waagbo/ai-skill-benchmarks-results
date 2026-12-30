# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**Who can add and remove members of a board? (TASK.md says only members can see or change a board, and the seed data has an Owner and a Member.)**
- Owner only (Recommended)
- Any member

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Which labels can a board use? The screenshots show Content, Design, Development, Marketing and Research, and 'Add a label' in the card dialog.**
- Fixed five (Recommended)
- Users create labels

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**Two people may have the same board open. What should the second person see when the first one changes something?**
- On reload (Recommended)
- Warn on conflict
- Live updates

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: another option was chosen.*


## 2. After 1 minutes

**Where should the automated tests sit? Proposed: (1) the HTTP API against a real PostgreSQL in Docker: access rules, roles, moves, save conflicts. Misses anything in the UI. (2) A browser driving the running AppHost: sign-in, the test ids in TASK.md, drag, keyboard moves, the dialog. Slower, covers main paths only. (3) Small unit tests for filter and due-date rules.**
- All three (Recommended)
- API and unit only

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: another option was chosen.*
