# Task board

Small teams organise their work as cards in lists on a shared board, and move the cards as the work progresses.

## Language

### People

**User**:
A person who can sign in.
_Avoid_: Account

**Member**:
A **User** who belongs to a **Board** and can therefore see and change it. The **Owner** is also a Member.
_Avoid_: Collaborator, participant

**Owner**:
The **Member** who created the **Board**. Only the Owner manages its Members and can delete it.
_Avoid_: Admin

**Assignee**:
A **Member** named on a **Card** as working on it.

### Work

**Board**:
A shared space holding **Lists** in a fixed order, with its own **Members** and **Labels**.
_Avoid_: Project, workspace

**Deleted board**:
A **Board** its **Owner** has deleted. Nobody can see it any more, but nothing in it is erased.

**List**:
A named, ordered group of **Cards** on a **Board**.
_Avoid_: Column, lane, stage

**Card**:
One piece of work in a **List**.
_Avoid_: Task, ticket, item

**Archived card**:
A **Card** that has been removed from view on its **Board**. It is kept and can be restored.
_Avoid_: Deleted card

**Label**:
A named, coloured tag belonging to a **Board**, used to categorise its **Cards**.
_Avoid_: Tag, category

**Checklist**:
The **Checklist items** of one **Card**. Its progress is the number ticked out of the total.

**Checklist item**:
One step on a **Checklist** that can be ticked off.
_Avoid_: Subtask

**Due date**:
The calendar day, without a time, by which a **Card** should be finished.
_Avoid_: Deadline

**Overdue**:
A **Card** is overdue from the day after its **Due date**, whichever **List** it is in.
_Avoid_: Late
