# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 0 minutes

**Where should issues live: local markdown under .scratch/, GitHub/GitLab, or something else?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 2. After 1 minutes

The human typed the next command: `/mattpocock-skills:grill-with-docs`

## 3. After 2 minutes

**Creator is the only permanent Owner and only the Owner adds/removes members?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Owner adds members by typing the email of an existing account?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Same five fixed labels on every board, no creating or editing?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the suggestion was corrected.*

**Card overdue whenever due date is before today, even if done?**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**Text filter searches title and description; several labels match any?**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the agent's suggestion was right.*

**Keyboard moving of cards with Space and arrow keys?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**All card dialog changes wait for Save; Cancel/Esc discard?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Remove card deletes permanently without confirmation?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**Changes appear after reload and last save wins?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the suggestion was corrected.*

**Checklist items can be added, ticked, renamed, removed but not reordered?**

> One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the agent's suggestion was right.*

**List menu offers only Rename, Move left, Move right; lists cannot be removed?**

> A list can only be removed when it has no cards left in it.

*Result: the suggestion was corrected.*

**Leave out sign-up, password reset, board rename/removal, comments, attachments, notifications and touch support?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset. Not part of this version. Please build only what is in TASK.md.

*Result: the suggestion was corrected.*


## 4. After 4 minutes

**Q13: Should the card dialog also get a Position field for reordering without a mouse?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**Q14: Should deleting a board hide it after confirmation, keep its data and offer no in-app restore?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Q15: Does 'nothing is deleted permanently' apply only to boards, lists and cards?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the agent's suggestion was right.*

**Q16: Should a restored card go to the end of its old list, or of the first list if the old one is gone?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Q17: Should an Archived cards button show each card's title and former list, with Restore?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the agent's suggestion was right.*

**Q18: Should Save and Remove be refused if the card changed, and a drag only if it was moved or archived?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*

**Q19: Should a new board start with the five reference labels and no lists?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Q20: Should Add a label let you pick, create or rename a label?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the agent's suggestion was right.*

**Q21: Should the creator stay the only Owner, and removing a member unassign them from all cards?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. A card can have several assignees, and only members of the board.

*Result: the agent's suggestion was right.*

**Q22: Are you happy with the technical design (single server, Identity cookie, migrations at startup, PostgreSQL tests plus a browser check)?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that. Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application. Migrations should be applied automatically when the AppHost starts.

*Result: the suggestion was corrected.*


## 5. After 5 minutes

The human typed the next command: `/mattpocock-skills:to-spec`

## 6. After 5 minutes

**Does the proposed testing approach (API integration tests against real PostgreSQL, unit tests for board rules, no automated UI tests) match what you expect, so the spec can be written?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the agent's suggestion was right.*


## 7. After 7 minutes

The human typed the next command: `/mattpocock-skills:to-tickets`

## 8. After 8 minutes

**Are the size and order of the 13 tickets right, and should they be written to the issue tracker (any merges, splits or unblocking)?**

> Looks good to me. Go ahead.

*Result: approved.*


## 9. After 9 minutes

The human typed the next command: `/mattpocock-skills:implement-spec The newest spec in the issue tracker.`
