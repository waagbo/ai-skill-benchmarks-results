# Task board

Small teams organise their work as cards in lists on a board.

## Language

**User**:
A person who can sign in.
_Avoid_: Account

**Board**:
A team's shared set of lists and cards, visible only to its members.

**Member**:
A user who can see and change a particular board.

**Owner**:
The member who created a board. Only the owner adds and removes its members, and deletes and restores it.
_Avoid_: Admin

**List**:
A named column of cards on a board.
_Avoid_: Column

**Card**:
One piece of work, which sits in a list.
_Avoid_: Task, ticket

**Archived card**:
A card that was removed from its board. Members can restore it.
_Avoid_: Deleted card

**Deleted board**:
A board that its owner deleted. Its members no longer see it, and the owner can restore it.

**Label**:
A name with a colour that belongs to one board and marks its cards.
_Avoid_: Tag, category

**Checklist**:
The items of one card that are ticked off as the work goes on.

**Assignee**:
A member who works on a card.
