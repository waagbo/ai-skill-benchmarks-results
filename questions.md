# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 26 minutes

**Remove card deletes immediately with no confirmation or undo; should that stay, or should an undo be added?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**Is it right that only the board owner can add or remove members, and only people who already have an account?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**There is no registration or user administration, so nobody can sign in outside Development; is that acceptable for now?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset. It only has to run locally for now. No deployment and no CI pipeline. Do not make choices that would be unsafe in production.

*Result: the agent's suggestion was right.*

**Is it acceptable that others' changes appear only after a reload or next change, and that a conflicting second save is refused?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*

**Nothing is committed yet; should the agent commit the work?**

> Commit locally in sensible steps and leave the finished work on the branch that was checked out at the start. Do not push anything.

*Result: the agent's suggestion was right.*
