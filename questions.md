# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 0 minutes

**Where should issues be tracked (recommended: local markdown under .scratch/)?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 2. After 1 minutes

The human typed the next command: `/mattpocock-skills:grill-with-docs`

## 3. After 1 minutes

**Seeded users only, no sign-up or password reset?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Only owner adds/removes members by email?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Per-board labels, add but no renaming or deleting?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the suggestion was corrected.*

**Board delete/rename and list delete out of scope; list reordering via menu?**

> A list can only be removed when it has no cards left in it. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the suggestion was corrected.*

**Alt+arrow keyboard moving of cards?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**Nothing stored in card dialog until Save?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Remove card deletes permanently?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**No live updates, last save overwrites?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the suggestion was corrected.*

**Filter rules for text and labels?**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the agent's suggestion was right.*

**Overdue when due date is before today?**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**One checklist per card, no reordering?**

> One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the agent's suggestion was right.*

**Single ASP.NET Core server, Identity cookies, EF Core migrations?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application. It has to be Blazor WebAssembly with its own API. Serve both from the same address. The rest is up to you. EF Core with EF Core migrations.

*Result: the agent's suggestion was right.*


## 4. After 2 minutes

**Add a Position select next to List in the card dialog for keyboard reordering within a list?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: another option was chosen.*

**Should a deleted board be hidden but kept in the database, with name confirmation and no restore screen?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Can any Member view archived cards and restore them to the bottom of their original list?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Can a list with only archived cards be removed, with the Member choosing a list on restore?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. A list can only be removed when it has no cards left in it.

*Result: the agent's suggestion was right.*

**Should Save be refused if someone else edited, moved or archived the card since the dialog opened, keeping unsaved edits until reload?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*

**Should a new board start with the five design labels, unique names per board and shareable colours?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the agent's suggestion was right.*

**Are the leftovers right: one fixed Owner, removed member unassigned, no board rename, list reorder via menu, no touch/phone layouts?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. Desktop first. It should work down to a width of 1024 pixels. Current versions of Chrome, Edge and Firefox.

*Result: the agent's suggestion was right.*


## 5. After 2 minutes

The human typed the next command: `/mattpocock-skills:to-spec`

## 6. After 2 minutes

**Do the two proposed test seams (Playwright browser tests as the main one and API tests against real PostgreSQL, with no separate unit tests) match what you expect?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the suggestion was corrected.*


## 7. After 3 minutes

The human typed the next command: `/mattpocock-skills:to-tickets`

## 8. After 3 minutes

**Are the ticket sizes, blocking dependencies and merge/split choices right for the proposed 13 tickets, and do you approve publishing them?**

> Looks good to me. Go ahead.

*Result: approved.*


## 9. After 4 minutes

The human typed the next command: `/mattpocock-skills:implement-spec The newest spec in the issue tracker.`
