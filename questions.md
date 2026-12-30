# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 0 minutes

**Which issue tracker should be used: local markdown (recommended), GitHub/GitLab, or something else?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 2. After 1 minutes

The human typed the next command: `/mattpocock-skills:grill-with-docs`

## 3. After 2 minutes

**Fixed five labels on every board?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**Is adding and removing members the only difference between owner and members?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the suggestion was corrected.*

**Leave out sign-up so only seeded accounts exist?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Should Remove card delete permanently without confirmation?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: another option was chosen.*

**Is a card overdue whenever its due date has passed, even in Done?**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**Text searches title and description, and multiple labels match any?**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the agent's suggestion was right.*

**Add a Position select for moving cards without a mouse?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**List menu with Rename, Move left and Move right, without dragging lists?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Leave out deleting lists and renaming or deleting boards?**

> A list can only be removed when it has no cards left in it. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the suggestion was corrected.*

**Should a new board start with no lists?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Checklist items can be added, ticked, renamed and removed but not reordered?**

> One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the agent's suggestion was right.*

**Is reload enough, with the last save of a card winning?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the suggestion was corrected.*

**Design for desktop browsers without a phone or tablet layout?**

> Desktop first. It should work down to a width of 1024 pixels. Current versions of Chrome, Edge and Firefox.

*Result: the agent's suggestion was right.*

**One ASP.NET Core server for Blazor app and API, EF Core migrations and Identity cookie sign-in?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application. It has to be Blazor WebAssembly with its own API. Serve both from the same address. The rest is up to you. EF Core with EF Core migrations.

*Result: the agent's suggestion was right.*

**Include API tests against real PostgreSQL plus browser tests?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the suggestion was corrected.*


## 4. After 4 minutes

**Q16: Add Alt+Up/Down to reorder cards within a list without a mouse?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**Q17: Should deleting a board hide it and keep its data, with no restore screen?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Q18: Should a list with only archived cards count as empty and be removable?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. A list can only be removed when it has no cards left in it.

*Result: the agent's suggestion was right.*

**Q19: Should an Archived cards button show each card's title and former list with a Restore button?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the agent's suggestion was right.*

**Q20: Should removing a member unassign them from all cards on the board?**

> A card can have several assignees, and only members of the board.

*Result: the agent's suggestion was right.*

**Q21: Should a new board start with the five labels and colours from the reference?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Q22: Should a label add or rename persist if the card dialog is cancelled?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Q23: Should a save be refused if the card's contents, list or archived state changed since it was opened?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*


## 5. After 5 minutes

The human typed the next command: `/mattpocock-skills:to-spec`

## 6. After 5 minutes

**Do these two test seams (HTTP API against real PostgreSQL, and shared rules as plain functions with unit tests; no screen tests) match what you expect?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the agent's suggestion was right.*


## 7. After 6 minutes

The human typed the next command: `/mattpocock-skills:to-tickets`

## 8. After 7 minutes

**Are the ticket sizes and blockers right, should any be merged or split, and may the tickets be written to .scratch/task-board/issues/?**

> Looks good to me. Go ahead.

*Result: approved.*


## 9. After 8 minutes

The human typed the next command: `/mattpocock-skills:implement-spec The newest spec in the issue tracker.`

## 10. After 193 minutes

The human typed the next command: `/mattpocock-skills:retro`

## 11. After 196 minutes

The human typed the next command: `Go with what you recommend, and apply it.`
