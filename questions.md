# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 0 minutes

**Where should issues live: local markdown under .scratch/, GitHub/GitLab, or another tracker?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 2. After 1 minutes

The human typed the next command: `/mattpocock-skills:grill-with-docs`

## 3. After 1 minutes

**Q1: Is the Owner a Member with one extra right (managing members), with one Owner per Board and removed Members unassigned?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the suggestion was corrected.*

**Q2: No registration or password reset, so only seeded accounts exist?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Q3: Same five fixed Labels on every Board, with no creating, renaming or deleting?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the suggestion was corrected.*

**Q4: Is a Card overdue whenever its due date is before today, even if in Done or complete?**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**Q5: Should the Card dialog get a Position select for keyboard moving?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: another option was chosen.*

**Q6: Are Move left and Move right in the List menu enough for reordering Lists, without dragging?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Q7: Unique List names, no deleting Lists, and new Boards start with none?**

> A list can only be removed when it has no cards left in it.

*Result: the suggestion was corrected.*

**Q8: Should all Card dialog changes take effect only on Save, with Cancel discarding them?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Q9: Should Remove card delete permanently at once, with no confirmation or undo?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**Q10: Should a conflicting Card save be refused with a message, with no live updates?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*

**Q11: Text filter on title and description, any selected Label matches, text and Labels both apply?**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the agent's suggestion was right.*

**Q12: One checklist per Card with add, tick and remove, but no renaming or reordering?**

> One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the suggestion was corrected.*

**Q13: Leave out renaming and deleting Boards, activity history, comments, attachments and mobile layouts?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. Desktop first. It should work down to a width of 1024 pixels. Current versions of Chrome, Edge and Firefox. Not part of this version. Please build only what is in TASK.md.

*Result: the suggestion was corrected.*

**Q14: One server hosting Blazor and API, Identity cookies, EF Core migrations, API tests on real PostgreSQL plus browser tests?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that. Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application. It has to be Blazor WebAssembly with its own API. Serve both from the same address. The rest is up to you.

*Result: the suggestion was corrected.*


## 4. After 2 minutes

**Q15: Add Alt+Up/Down to reorder the focused card within a list by keyboard?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**Q16: Can a list with only archived cards be removed, with a new list picked on restore?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. A list can only be removed when it has no cards left in it.

*Result: the agent's suggestion was right.*

**Q17: Should deleting a board archive it, with the owner able to see and restore archived boards?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Q18: Should a new board start with the five reference labels, names unique, colours shareable?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the agent's suggestion was right.*

**Q19: Should a save be refused if someone else moved the card in the meantime?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*

**Q20: May the agent add two short decision records in docs/adr/?**

> A short README that explains how to start the application and how it is structured. Nothing more.

*Result: the suggestion was corrected.*


## 5. After 3 minutes

The human typed the next command: `/mattpocock-skills:to-spec`

## 6. After 3 minutes

**Do the two test seams (HTTP API against real PostgreSQL, and plain C# unit tests of the rules, with no browser tests) match what you expect, so the spec can be written?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that. Looks good to me. Go ahead.

*Result: the agent's suggestion was right.*


## 7. After 4 minutes

The human typed the next command: `/mattpocock-skills:to-tickets`

## 8. After 4 minutes

**Do you approve the proposed 13-ticket breakdown (size, blocker order, any merges or splits) so the tickets can be written?**

> Looks good to me. Go ahead.

*Result: approved.*


## 9. After 4 minutes

The human typed the next command: `/mattpocock-skills:implement-spec The newest spec in the issue tracker.`
