# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**Who can add and remove members of a board? (TASK.md says boards have members and Alice is the owner of the seeded one, but not who manages them. There is no sign-up, so only existing users can be added.)**
- Owner only (Recommended)
- Any member

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**In the card dialog, when should changes to the checklist, labels, assignees, list and due date be stored? (The reference design has Save and Cancel buttons.)**
- All on Save (Recommended)
- Items save instantly

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should users be able to manage labels? (The reference shows Content, Design, Development, Marketing and Research.)**
- Fixed five (Recommended)
- Editable per board

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**When two members have the same board open, how should one see the other's changes?**
- On reload (Recommended)
- Real time

> Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*


## 2. After 2 minutes

****Remove card** deletes the card permanently, at once, without a confirmation step.**

> You suggest: "**Remove card** deletes the card permanently, at once, without a confirmation step." Please change that. Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: corrected, because it went against the task.*

**Lists cannot be removed in V1.**

> You suggest: "Lists cannot be removed in V1." Please change that. A list can only be removed when it has no cards left in it.

*Result: corrected, because it went against the task.*

**If two people save the same card, the last save wins.**

> You suggest: "If two people save the same card, the last save wins." Please change that. If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: corrected, because it went against the task.*

**| End to end | Sign-in and sign-out, each numbered feature, all `data-testid` attributes, drag and drop, moving by keyboard only, persistence after reload |**

> You suggest: "| End to end | Sign-in and sign-out, each numbered feature, all `data-testid` attributes, drag and drop, moving by keyboard only, persistence after reload |" Please change that. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: corrected, because it went against the task.*


## 3. After 2 minutes

The human typed the next command: `/agent-skills:build auto`

## 4. After 4 minutes

**Approve the plan and start the build, including the sign-in and permission changes, extra packages, open choices, and committing on a new branch build/v1?**

> Commit locally in sensible steps and leave the finished work on the branch that was checked out at the start. Do not push anything. Looks good to me. Go ahead.

*Result: the suggestion was corrected.*


## 5. After 84 minutes

The human typed the next command: `/agent-skills:review`
