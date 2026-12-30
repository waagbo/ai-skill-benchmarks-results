# Task board

This context is the task board for a small team. People organise work as cards in lists on a board.

## Language

**Board**:
A group of lists that a team uses to plan work. A board has members, and only its members can open it.
_Avoid_: Project, workspace

**List**:
A named column on a board that holds cards in a fixed order.
_Avoid_: Column, stage

**Card**:
A unit of work on a board. A card has a title, a description, labels, a due date, a checklist and assignees.
_Avoid_: Task, ticket, item

**Label**:
A named colour tag on a card. The label name is always visible, so colour is never the only signal.
_Avoid_: Tag, category

**Checklist item**:
A step on a card that a user marks as done.
_Avoid_: Subtask, to-do

**Assignee**:
A board member who is responsible for a card.

**Member**:
A user who can open and change a board.

**Owner**:
A board member who can also add members to the board.

**Board overview**:
The page that lists the boards of the signed-in user.

**Due date**:
The day on which a user expects a card to be done. A card is overdue when its due date is before today.

**Filter**:
A temporary view that shows only cards that match a text or a label.

**Sign-in**:
The act of a user proving their identity with an email address and a password.
