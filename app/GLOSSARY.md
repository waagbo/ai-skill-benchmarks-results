# Task board

Small teams organise their work as cards in lists on a shared board, and move the cards as the work progresses.

## Language

### Boards and people

**User**:
A person who can sign in.
_Avoid_: Account

**Board**:
A shared space where one team organises its work in **Lists** of **Cards**.
_Avoid_: Project, workspace

**Member**:
A **User** who belongs to a **Board** and can see and change it. This includes the **Owner**.
_Avoid_: Participant, collaborator

**Owner**:
The one **Member** who can also add and remove **Members** and delete the **Board**. This is the **User** who created it.
_Avoid_: Admin

**Deleted board**:
A **Board** that its **Owner** has taken away from all its **Members**. It is kept, but cannot be restored in the app.

**Assignee**:
A **Member** assigned to a **Card**. A card can have several.
_Avoid_: Card owner

### Work

**List**:
A named column of **Cards** on a **Board**. The lists of a board have a set order.
_Avoid_: Column, stage, status

**Card**:
A piece of work on a **Board**, in one **List** at a time.
_Avoid_: Task, ticket

**Archived card**:
A **Card** that has been taken off its **Board** but is kept and can be restored.
_Avoid_: Deleted card

**Label**:
A marker belonging to one **Board**, used to group its **Cards**. It has a name that is unique on the board and one of the board's set colours.
_Avoid_: Tag, category

**Due date**:
The calendar day by which a **Card** should be finished, with no time of day.
_Avoid_: Deadline

**Overdue**:
The state of a **Card** from the day after its **Due date**.
_Avoid_: Late

**Checklist**:
The steps of a **Card**, shown with how many are ticked. A card has at most one.

**Checklist item**:
One step in a **Checklist**, either ticked or not.
_Avoid_: Subtask
