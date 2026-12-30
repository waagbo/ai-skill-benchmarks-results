# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**TASK.md says a board has members and Alice is its owner, but not who manages membership. Who may add and remove members? (There is no sign-up, so only people with an existing account can be added, by email.)**
- Owner only (Recommended)
- Any member

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**The design shows five labels (Content, Design, Development, Marketing, Research) and an 'Add a label' action on a card. Where do labels come from?**
- Fixed five (Recommended)
- Five plus new ones
- Full management

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**TASK.md covers adding, renaming and reordering lists, but never deleting lists or boards. What should be in this version?**
- Neither (Recommended)
- Empty lists only
- Lists and boards

> A list can only be removed when it has no cards left in it. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the suggestion was corrected.*

**When two people have the same board open, should one see the other's changes without reloading?**
- No, on reload (Recommended)
- Yes, live

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*


## 2. After 4 minutes

**Should new boards start with the five design labels, or none?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Is it acceptable that there is no way to create a user outside Development, or should there be a command for it?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Is it acceptable that removing a card deletes it permanently on one click?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**Do you approve the spec, or what should change?**

> Looks good to me. Go ahead.

*Result: approved.*

**| End to end | Playwright with Chrome against the app started by Aspire: every `data-testid`, each feature at least once, drag and keyboard moves, persistence |**

> You suggest: "| End to end | Playwright with Chrome against the app started by Aspire: every `data-testid`, each feature at least once, drag and keyboard moves, persistence |" Please change that. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: corrected, because it went against the task.*


## 3. After 6 minutes

The human typed the next command: `/agent-skills:build auto`

## 4. After 8 minutes

**Approve the plan and run all 19 tasks without further stops (including the sensitive ones), with the listed choices such as working on a new branch feature/task-board-v1, or change any of them?**

> Commit locally in sensible steps and leave the finished work on the branch that was checked out at the start. Do not push anything. Looks good to me. Go ahead.

*Result: the suggestion was corrected.*


## 5. After 156 minutes

The human typed the next command: `/agent-skills:review`
