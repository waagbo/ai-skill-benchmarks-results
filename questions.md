# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**Where should the automated tests of the task board observe behaviour?**
- HTTP API + browser (Recommended)
- Those plus component tests
- HTTP API only

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: another option was chosen.*

**Who may add and remove members of a board? The seed data has an Owner and a Member, but TASK.md does not say what differs.**
- Only the owner (Recommended)
- Any member

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**'Remove card' cannot be undone. TASK.md says card-dialog-remove removes the card, and an automated check will click it. How should it behave?**
- Remove, offer Undo (Recommended)
- Ask to confirm first
- Remove at once

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**Where do a board's labels come from? TASK.md does not ask for creating or editing labels.**
- Fixed five (Recommended)
- Members can create labels

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*


## 2. After 59 minutes

**Nothing is committed; do you want the work put on a branch?**

> Commit locally in sensible steps and leave the finished work on the branch that was checked out at the start. Do not push anything.

*Result: the suggestion was corrected.*
