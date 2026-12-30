# Task board

A shared board on which a small team organises its work and follows its progress.

## Language

### People

**User**:
A person who can sign in.
_Avoid_: Account

**Member**:
A **User** who has access to a **Board**. A member can do everything on it except what is reserved for the **Owner**.
_Avoid_: Participant, collaborator

**Owner**:
The one **Member** of a **Board** who manages its members and can delete it.
_Avoid_: Admin

**Assignee**:
A **Member** named on a **Card** as one of the people working on it.

### Work

**Board**:
A team's collection of **Lists**, with its own **Members** and **Labels**.
_Avoid_: Project, workspace

**List**:
A named column on a **Board** holding **Cards** in order.
_Avoid_: Column, lane

**Card**:
A piece of work, which sits in one **List**.
_Avoid_: Task, ticket

**Archived Card**:
A **Card** that has been removed from its **Board** but is kept and can be restored.
_Avoid_: Deleted card

**Label**:
A named, coloured tag belonging to a **Board**, used to categorise its **Cards**.
_Avoid_: Tag, category

**Checklist**:
The steps of a **Card**. A card has at most one.

**Checklist item**:
One step in a **Checklist**, which can be ticked off.
_Avoid_: Subtask

**Due date**:
The calendar day by which a **Card** is meant to be finished.
_Avoid_: Deadline

**Overdue**:
A **Card** is overdue from the day after its **Due date**.
