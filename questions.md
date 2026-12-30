# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 11 minutes

The human typed the next command: `This is step 2 of 5 for the application described in TASK.md in this directory: the data layer. Build the data model, the migrations and the seed data. The project setup is in the repository. Leave the backend and the frontend for the later steps. I am the product owner and available if you have questions. Note my answers in the repository for the later steps.`

## 2. After 11 minutes

**The task board's seed data has five card labels (Content, Design, Development, Marketing, Research). Is that a fixed set, or can users create and edit labels on a board?**
- Fixed set (Recommended)
- Editable per board

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**A board has an owner (Alice on Website relaunch) and members (Bob). Who may add and remove members?**
- Only the owner (Recommended)
- Every member

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**The card dialog has 'Remove card'. Should that delete the card for good, or archive it so it can be brought back later?**
- Delete for good (Recommended)
- Archive

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: another option was chosen.*


## 3. After 12 minutes

**You said the owner can delete a board, and also that nothing is deleted permanently. What should deleting a board do?**
- Hide, owner can restore (Recommended)
- Hide, no restore screen
- Erase for good

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**A card has a checklist. If a user removes an item from it, should that item also be kept and be restorable, like an archived card?**
- Archive and restore
- Remove for good (Recommended)
- Items can't be removed

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: another option was chosen.*

**When the owner removes a member who is assigned to cards, what should happen to those assignments?**
- Keep, but hide (Recommended)
- Unassign for good

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Each board has its own labels. Which labels should a newly created board start with?**
- The five from the design (Recommended)
- None

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 4. After 29 minutes

The human typed the next command: `This is step 3 of 5 for the application described in TASK.md in this directory: the backend. Build the API with everything that the server has to do, including the sign-in. The project setup and the data layer are in the repository. Leave the frontend for the next step. I am the product owner and available if you have questions. Note my answers in the repository for the later steps.`

## 5. After 31 minutes

**Deleted boards and removed checklist items are kept in the database. Do they also need a way to restore them, as archived cards do?**
- Neither (Recommended)
- Deleted boards only
- Checklist items only
- Both

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Not part of this version. Please build only what is in TASK.md.

*Result: the agent's suggestion was right.*

**The card dialog saves all fields at once. Two people have the same card open: one saves, then the other saves. What should happen to the second save?**
- Reject it (Recommended)
- Last save wins

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*

**Which lists does a new board start with?**
- No lists (Recommended)
- The four of the design

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**What should the text filter on a board search? The answer decides what the server sends with each card on the board.**
- Title + description (Recommended)
- Title only
- Also checklist items

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the agent's suggestion was right.*


## 6. After 48 minutes

The human typed the next command: `This is step 4 of 5 for the application described in TASK.md in this directory: the frontend. Build every page and dialog, connected to the backend. The reference design is in the reference folder. The project setup, the data layer and the backend are in the repository. I am the product owner and available if you have questions. Note my answers in the repository for the last step.`

## 7. After 49 minutes

**TASK.md says a card move must also be possible without a mouse, but the screenshots show no control for it. How should it work?**
- Menu on each card (Recommended)
- Keyboard shortcuts only
- Inside the card dialog

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: another option was chosen.*

**TASK.md says users can reorder lists. Each list has a ⋯ menu in the screenshot. How should reordering work?**
- List menu only (Recommended)
- Menu and drag

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**The card dialog has Cancel and Save. If the user has edited something and then presses Cancel or Escape, what should happen?**
- Ask first (Recommended)
- Discard at once

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 8. After 122 minutes

The human typed the next command: `This is step 5 of 5 for the application described in TASK.md in this directory: review and documentation. The application is in the repository. Review all of it against TASK.md and the reference design in the reference folder, and correct what you find. Also build the architecture overview and the test overview, with the nib:architecture and nib:testing skills. I am the product owner and available if you have questions.`
