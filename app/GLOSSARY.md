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
Text a **Member** has written on a **Card**, with its author and the time it was written. It cannot be edited.
_Avoid_: Note, message, reply

**Deleted comment**:
A **Comment** that its author or the **Board**'s **Owner** has deleted. It is kept, but the app offers no way to see or restore it.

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
A **User** with access to a particular **Board**, as exactly one of its **Owner**, an **Editor** or a **Viewer**.
_Avoid_: Participant, collaborator

**Owner**:
The one **Member** of a **Board** who can do all that an **Editor** can, and also manages its Members and their roles and can delete it.
_Avoid_: Admin

**Editor**:
A **Member** who can change a **Board**, but cannot manage its Members or delete it.

**Viewer**:
A **Member** who can read everything on a **Board** and change nothing, not even by writing a **Comment**.
_Avoid_: Follower, observer, guest

**Assignee**:
An **Owner** or **Editor** put on a **Card** as responsible for it.
