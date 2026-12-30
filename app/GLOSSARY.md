# Task board

Small teams organise their work as cards in lists on a board, and move the cards as the work progresses.

## Language

### Boards and work

**Board**:
A team's shared space for its work, holding **Lists**, **Cards** and **Labels**.
_Avoid_: Project, workspace

**List**:
A named column of **Cards**, with a place in the order of its **Board**'s Lists. Its name carries no meaning, so a List called "Done" behaves like any other.
_Avoid_: Column, status, stage

**Card**:
A piece of work on a **Board**, held in one **List** at a time.
_Avoid_: Task, ticket, item

**Archived card**:
A **Card** taken off its **Board** but kept, so that it can be seen and restored. The design's "Remove card" action archives.
_Avoid_: Deleted card, removed card

**Removed list**:
A **List** taken off its **Board** when it holds no **Cards** other than **Archived cards**. It is kept, and returns as the last List when one of them is restored.
_Avoid_: Deleted list

**Deleted board**:
A **Board** its **Owner** has taken away from every **Member**. Its contents are kept, but the app offers no way to restore it.

**Label**:
A named tag in one of the set colours, belonging to one **Board** and put on any of its **Cards**.
_Avoid_: Tag, category

**Checklist**:
The single set of **Checklist items** on a **Card**.

**Checklist item**:
A step in a **Checklist** that can be ticked. It has no **Assignee** or **Due date** of its own.
_Avoid_: Subtask, to-do

**Comment**:
Something a **User** has written on a **Card**, kept with its author and the time. It cannot be edited.
_Avoid_: Note, message

**Deleted comment**:
A **Comment** its author or the **Owner** has taken off its **Card**. It is kept, but the app offers no way to see or restore it.

**Due date**:
The calendar day, without a time, by which a **Card** should be finished.
_Avoid_: Deadline

**Overdue**:
The state of a **Card** from the day after its **Due date**.
_Avoid_: Late

### People

**User**:
A person who can sign in.
_Avoid_: Account

**Member**:
A **User** on a particular **Board**, as its **Owner**, an **Editor** or a **Viewer**. Only Members can see the Board.
_Avoid_: Participant, collaborator

**Owner**:
The one **Member** of a **Board** who can change it, manage its Members and their roles, and delete it.
_Avoid_: Admin

**Editor**:
A **Member** who can change what is on a **Board**, but cannot manage its Members or delete it.

**Viewer**:
A **Member** who follows a **Board**: sees all of it and changes nothing.
_Avoid_: Observer, guest

**Assignee**:
A **Member** put on a **Card** as responsible for it. A **Viewer** cannot be one.
