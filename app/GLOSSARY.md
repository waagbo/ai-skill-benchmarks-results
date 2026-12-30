# Task board

Small teams organise work as cards in lists on a board and move the cards as the work progresses.

## Language

### People

**User**:
A person who can sign in.
_Avoid_: Account

**Member**:
A **User** with access to a **Board**. Every **Member** can see and change the board's content.
_Avoid_: Participant, collaborator

**Owner**:
The **Member** who can also add and remove other members and delete the **Board**.
_Avoid_: Admin

**Assignee**:
A **Member** assigned to a **Card**.

### Board content

**Board**:
A shared workspace holding **Lists**, **Labels** and **Members**.
_Avoid_: Project

**List**:
A named column of **Cards** on a **Board**, in an order the members choose.
_Avoid_: Column, lane, status

**Card**:
A piece of work, sitting at one position in one **List**.
_Avoid_: Task, ticket, issue

**Archived Card**:
A **Card** taken off the board by removing it. It is kept and can be restored.
_Avoid_: Deleted card

**Label**:
A named, coloured tag belonging to one **Board**, used to categorise its **Cards**.
_Avoid_: Tag, category

**Checklist**:
The one set of **Checklist Items** on a **Card**.

**Checklist Item**:
A step on a **Checklist** that can be ticked off.
_Avoid_: Subtask

**Due Date**:
The calendar day, without a time, by which a **Card** should be done.
_Avoid_: Deadline

**Overdue**:
A **Card** whose **Due Date** is earlier than today.
