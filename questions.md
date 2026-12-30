# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**TASK.md says cards have labels, and the card dialog has "+ Add a label", but it doesn't say whether users can create labels. What should labels be?**
- Fixed five (Recommended)
- Members can create
- Full management

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**Seed data makes Alice the Owner and Bob a Member of the board. Who should be able to add and remove members? (Only existing accounts can be added; I assume there is no self-registration.)**
- Owner only (Recommended)
- Members add, owner removes
- Any member, both

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Several members may work on the same board at once. What should happen when someone else changes it?**
- Warn on conflict (Recommended)
- Last save wins
- Live updates

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*

**Cards must be movable without a mouse. The dialog's List field covers moving between lists, but not reordering within a list. How should that work?**
- Move menu on card (Recommended)
- Keyboard shortcuts
- Both

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*


## 2. After 4 minutes

**Conflicts: dragging or removing a card changed by someone else is also refused; for list and label names the last save wins. OK?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*

**Sign-in: should five failed attempts lock the account for five minutes?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**Checklists: items can be added, ticked and removed, but not renamed. OK?**

> One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the suggestion was corrected.*

**What does a new board contain? (default: no lists and no labels)**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Where is "Delete board"? (default: in the Members dialog, owner only, with confirmation)**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should "Remove card" ask first? (default: no, it deletes permanently at once)**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**Is a past-due card in Done overdue? (default: yes)**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**Do you approve the spec, or what should change?**

> Looks good to me. Go ahead.

*Result: approved.*

**Deleting or archiving lists, renaming boards, restoring removed cards: not requested.**

> You suggest: "Deleting or archiving lists, renaming boards, restoring removed cards: not requested." Please change that. A list can only be removed when it has no cards left in it.

*Result: corrected, because it went against the task.*

**| E2E | The verification contract's `data-testid` flows, drag and drop, keyboard move, persistence after reload |**

> You suggest: "| E2E | The verification contract's `data-testid` flows, drag and drop, keyboard move, persistence after reload |" Please change that. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: corrected, because it went against the task.*


## 3. After 7 minutes

The human typed the next command: `/agent-skills:build auto`

## 4. After 12 minutes

**Approve the 21-task plan, its open choices and high-risk sign-off so the build can start (or approve but pause at high-risk tasks)?**

> Looks good to me. Go ahead.

*Result: approved.*


## 5. After 177 minutes

The human typed the next command: `/agent-skills:review`
