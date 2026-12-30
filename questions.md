# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 0 minutes

**Where should issues be tracked (local markdown, GitHub/GitLab, or something else)?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 2. After 1 minutes

The human typed the next command: `/mattpocock-skills:grill-with-docs`

## 3. After 1 minutes

**Owner and Member differ only in member management; one owner per board**

> Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Add Members by email of existing user, no invitations or sign-up**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Only cards can be deleted; lists and boards cannot**

> A list can only be removed when it has no cards left in it. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the suggestion was corrected.*

**Remove card deletes permanently with confirmation**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**New board starts with no lists and the same five labels**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Labels are fixed, no creating, renaming or recolouring**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the suggestion was corrected.*

**When is a card overdue**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**Text and label filtering behaviour**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the agent's suggestion was right.*

**Moving cards and lists without a mouse or by menu**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**Card dialog edits kept only on Save**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Changes visible on reload, last save wins**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the suggestion was corrected.*

**One server serving WASM and API with Identity cookie**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application. It has to be Blazor WebAssembly with its own API. Serve both from the same address. The rest is up to you. Please follow the verification contract in TASK.md exactly.

*Result: the agent's suggestion was right.*

**API tests against real PostgreSQL plus a few browser tests**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the suggestion was corrected.*


## 4. After 2 minutes

**Add Move up and Move down to each card for keyboard reordering within a list?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**Reorder lists via Move left/right in the list menu, with no list dragging?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should deleted boards be hidden but kept in the database, with no restore screen?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Does a list with only archived cards count as empty, with restore going to the old list or a chosen one?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. A list can only be removed when it has no cards left in it.

*Result: the agent's suggestion was right.*

**Can members add, rename and recolour labels but not remove them, with unique names and immediate effect?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the agent's suggestion was right.*

**Can checklist items be added, renamed and removed, with removal permanent after Save?**

> One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the agent's suggestion was right.*

**Unassign a removed member from all cards, with no owner leaving or transfer and no self-removal?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. A card can have several assignees, and only members of the board.

*Result: the agent's suggestion was right.*

**Refuse Save if the card was edited, moved or archived since opening, keeping typed text until reload, and refuse stale drags?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*


## 5. After 2 minutes

The human typed the next command: `/mattpocock-skills:to-spec`

## 6. After 3 minutes

The human typed the next command: `/mattpocock-skills:to-tickets`

## 7. After 3 minutes

**Is the size of the tickets right?**

> Looks good to me. Go ahead.

*Result: approved.*

**Are the blocking edges right?**

> Looks good to me. Go ahead.

*Result: approved.*

**Should any tickets be merged or split?**

> Looks good to me. Go ahead.

*Result: approved.*


## 8. After 4 minutes

The human typed the next command: `/mattpocock-skills:implement-spec The newest spec in the issue tracker.`

## 9. After 226 minutes

The human typed the next command: `Commit locally in sensible steps and leave the finished work on the branch that was checked out at the start. Do not push anything.`
