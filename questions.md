# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**The task has sign-in but never mentions sign-up. How do people get accounts?**
- Seeded only (Recommended)
- Owner creates accounts
- Self-registration

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Who can add and remove board members?**
- Owner only (Recommended)
- Any member

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**The screenshots show five labels (Content, Design, Development, Marketing, Research). Can users manage the set of labels?**
- Fixed five (Recommended)
- Editable per board

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**When two people have the same board open, when should one see the other's changes?**
- On reload (Recommended)
- On reload + conflicts
- Live

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: another option was chosen.*


## 2. After 2 minutes

****Remove card** deletes the card permanently, without a confirmation step.**

> You suggest: "**Remove card** deletes the card permanently, without a confirmation step." Please change that. Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: corrected, because it went against the task.*

****Testing:** unit tests, API tests against a real PostgreSQL, and browser tests that use your `data-testid` names.**

> You suggest: "**Testing:** unit tests, API tests against a real PostgreSQL, and browser tests that use your `data-testid` names." Please change that. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: corrected, because it went against the task.*


## 3. After 3 minutes

**Deleting labels and lists, renaming boards: not requested.**

> You suggest: "Deleting labels and lists, renaming boards: not requested." Please change that. A list can only be removed when it has no cards left in it.

*Result: corrected, because it went against the task.*


## 4. After 3 minutes

The human typed the next command: `/agent-skills:build auto`

## 5. After 5 minutes

**Approve the plan and task list (including sign-in, packages, UI checks, volume recreation, commit) to start building?**

> Looks good to me. Go ahead.

*Result: approved.*

****No account lockout or rate limiting.** Passwords can be guessed without limit.**

> You suggest: "**No account lockout or rate limiting.** Passwords can be guessed without limit." Please change that. Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: corrected, because it went against the task.*


## 6. After 84 minutes

The human typed the next command: `/agent-skills:review`
