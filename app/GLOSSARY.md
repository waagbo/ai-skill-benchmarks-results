# Task board

A shared board where small teams organise work as cards in lists and move the cards as the work progresses.

## Language

### Board and work

**Board**:
A team's shared workspace, holding its own **Lists** and **Labels**, visible only to its **Members**.
_Avoid_: Project, workspace

**Deleted board**:
A **Board** its **Owner** has deleted: no longer visible to any **Member**, but not destroyed.

**List**:
A named column of **Cards** with a fixed place in the order of its **Board**.
_Avoid_: Column, lane, stage, status

**Card**:
One piece of work, placed at a position in a **List**.
_Avoid_: Task, ticket, issue

**Archived card**:
A **Card** taken off its **Board** that can be seen and restored. No **Card** is ever deleted.
_Avoid_: Deleted card, removed card

**Label**:
A named, coloured tag belonging to one **Board**, used to categorise its **Cards**.
_Avoid_: Tag, category

**Checklist**:
The single set of tickable items on a **Card**.
_Avoid_: Subtasks, todos

**Due date**:
The calendar day, without a time, by which a **Card** is meant to be done.
_Avoid_: Deadline

**Overdue**:
Said of a **Card** from the day after its **Due date**.
_Avoid_: Late, expired

### People

**User**:
A person who can sign in with an email address and password.
_Avoid_: Account

**Member**:
A **User** who has access to a **Board**. Every **Member** is either its **Owner** or an ordinary member.
_Avoid_: Collaborator, participant

**Owner**:
The **Member** who can also manage the other **Members** and delete the **Board**.
_Avoid_: Admin

**Assignee**:
A **Member** named as responsible for a **Card**.
_Avoid_: Assigned user
