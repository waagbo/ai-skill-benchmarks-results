# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**The reference shows five labels (Content, Design, Development, Marketing, Research) and an 'Add a label' link in the card dialog, but TASK.md does not say who defines labels. How should labels work?**
- Fixed set of five (Recommended)
- Members can create

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**TASK.md says a board has members, and the seed data has an Owner and a Member, but it does not say who may change the member list. Who can add and remove board members?**
- Only the owner (Recommended)
- Any member

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**TASK.md has sign-in but no registration, so outside the Development seed data there is no way to create a user. What should this version do about that?**
- Leave it out (Recommended)
- First user from config

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset. It only has to run locally for now. No deployment and no CI pipeline. Do not make choices that would be unsafe in production.

*Result: the agent's suggestion was right.*
