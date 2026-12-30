# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 0 minutes

**Where should issues live: local markdown files, GitHub/GitLab, or another tracker?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 2. After 1 minutes

The human typed the next command: `/mattpocock-skills:grill-with-docs`

## 3. After 2 minutes

**Is the Owner simply a Member with one extra right, adding and removing members?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the suggestion was corrected.*

**Can we leave out sign-up and password reset?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Should every change in the card dialog wait until Save?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should Remove card delete the card permanently and at once?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**Should each card get a ⋯ menu for moving without a mouse?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**Is it enough to rename a list and move it left or right, with no deleting?**

> A list can only be removed when it has no cards left in it.

*Result: the suggestion was corrected.*

**Can boards be created but never renamed or deleted?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the suggestion was corrected.*

**Should every board have the same five fixed labels?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the suggestion was corrected.*

**Should a card be overdue purely by its date?**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**Should the text filter search titles and descriptions, and several labels match any?**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the agent's suggestion was right.*

**Do we stop at what TASK.md asks for?**

> Not needed now. It is fine that others see changes after a reload. Desktop first. It should work down to a width of 1024 pixels. Current versions of Chrome, Edge and Firefox. Not part of this version. Please build only what is in TASK.md.

*Result: the agent's suggestion was right.*

**Are you happy with this technical setup (single server, Identity cookie, EF Core migrations, API and browser tests)?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that. Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application. It has to be Blazor WebAssembly with its own API. Serve both from the same address. The rest is up to you.

*Result: the suggestion was corrected.*


## 4. After 3 minutes

**Q13: Add Alt+Up/Down on a focused card for reordering without a mouse?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**Q14: Can a list be removed if only archived cards are left in it?**

> A list can only be removed when it has no cards left in it.

*Result: the agent's suggestion was right.*

**Q15: Add an 'Archived cards' button listing archived cards with Restore?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the agent's suggestion was right.*

**Q16: Should deleting a board hide it but keep its data?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Q17: Should a new board start with the five labels, with members adding and renaming them?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the agent's suggestion was right.*

**Q18: Should a conflicting save be refused so the other user's change is not overwritten?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*

**Q19: Can members permanently remove a checklist item?**

> One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the agent's suggestion was right.*

**Q20: Are the small defaults (non-empty names, drop behaviour when filtering, unknown email error, seed texts) fine?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 5. After 4 minutes

The human typed the next command: `/mattpocock-skills:to-spec`

## 6. After 6 minutes

The human typed the next command: `/mattpocock-skills:to-tickets`

## 7. After 7 minutes

**Do you approve the proposed 13-ticket breakdown (size, blocking order, any merges or splits) so the ticket files can be written?**

> Looks good to me. Go ahead.

*Result: approved.*


## 8. After 8 minutes

The human typed the next command: `/mattpocock-skills:implement-spec The newest spec in the issue tracker.`
