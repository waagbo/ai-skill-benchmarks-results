# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 64 minutes

**Confirm: only a board's owner can add or remove members, and with no sign-up only the three seeded users exist.**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**Confirm: every board has the same five labels and users can't create their own.**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the suggestion was corrected.*

**Confirm: Remove card acts immediately, with no confirmation or undo.**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**Confirm: saving a card someone else has edited is refused, and otherwise others' changes appear when the board is reloaded.**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*

**Confirm: the text filter searches titles and descriptions, and picking several labels shows cards with any of them.**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the agent's suggestion was right.*

**All 28 API tests (mostly access control) and 22 browser tests pass.**

> You suggest: "All 28 API tests (mostly access control) and 22 browser tests pass." Please change that. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: corrected, because it went against the task.*
