# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**TASK.md says boards have members but not who manages them. Who can add or remove members of a board?**
- Owner only (Recommended)
- Any member

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**The card dialog has 'Add a label'. Where do labels come from?**
- Fixed set (Recommended)
- Editable per board

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**TASK.md only mentions sign-in, and the seed data exists only in Development. How do user accounts get created?**
- Seeded only (Recommended)
- Self-registration

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**When two members have the same board open, should one see the other's changes without reloading?**
- No, on reload (Recommended)
- Yes, live

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*


## 2. After 2 minutes

****Remove card** deletes the card permanently, without a confirmation step, so that the verification contract's single action removes it.**

> You suggest: "**Remove card** deletes the card permanently, without a confirmation step, so that the verification contract's single action removes it." Please change that. Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: corrected, because it went against the task.*

**Deleting or archiving lists. Restoring removed cards.**

> You suggest: "Deleting or archiving lists. Restoring removed cards." Please change that. A list can only be removed when it has no cards left in it.

*Result: corrected, because it went against the task.*

**| Tests | xUnit v3, Testcontainers for PostgreSQL, bUnit, Playwright for .NET |**

> You suggest: "| Tests | xUnit v3, Testcontainers for PostgreSQL, bUnit, Playwright for .NET |" Please change that. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: corrected, because it went against the task.*


## 3. After 3 minutes

The human typed the next command: `/agent-skills:build auto`

## 4. After 3 minutes

**Do you approve the plan and task list (including the spec) so all 16 tasks can be run without stopping, or should anything change?**

> Looks good to me. Go ahead.

*Result: approved.*


## 5. After 96 minutes

The human typed the next command: `/agent-skills:review`
