# Spec: Task board

Status: resolved

This spec builds on `TASK.md` and the screenshots in `reference/`. The **verification contract** (start command, address, seeding rule and `data-testid` attributes) and the **seed data** in `TASK.md` are binding and are not repeated here. Where this spec and `TASK.md` differ, this spec records a later decision by the product owner. Terms are defined in `GLOSSARY.md`. See also the ADRs in `docs/adr/`.

## Problem Statement

A small team needs to see what work it has, where each piece stands and who is on it. Without a shared board, that lives in people's heads and messages: overdue work goes unnoticed, two people can pick up the same thing, and nobody can tell what is left to do.

## Solution

A web application in the style of Trello. A team shares a Board, organises work as Cards in Lists, and moves the Cards as the work progresses. A Card carries a title, description, Labels, Due date, Checklist and Assignees. Members can filter what they see, and only Members can see or change a Board. Nothing is deleted permanently.

## User Stories

### Sign-in

1. As a User, I want to sign in with my email and password, so that I can reach my Boards.
2. As a User, I want to be told when sign-in fails, without being told which of the two was wrong, so that I can try again and others cannot probe for Users.
3. As a User, I want repeated failed attempts to be blocked for a while, so that my password cannot be guessed by brute force.
4. As a visitor, I want every page except sign-in to send me to sign-in, so that nothing is exposed to people who are not signed in.
5. As a User, I want to stay signed in when I reload the page, so that I am not interrupted.
6. As a User, I want to sign out, so that nobody else using my browser can see my Boards.

### Boards

7. As a User, I want to see the Boards I am a Member of after signing in, so that I can open the one I need.
8. As a User with no Boards, I want an overview that still lets me create one, so that I can get started.
9. As a User, I want to create a Board with a name, so that my team has a place for its work.
10. As the creator of a Board, I want to be its Owner, so that I decide who is on it.
11. As a Member, I want to see the Board's name and its Members, so that I know where I am and who I work with.
12. As an Owner, I want to delete a Board after confirming, so that finished or mistaken Boards disappear for everyone.
13. As a team, we want a Deleted board's contents to be kept, so that nothing is lost permanently.

### Members

14. As a Member, I want to see who the Members are and who the Owner is, so that I know whom to ask.
15. As an Owner, I want to add a Member by typing the email of an existing User, so that they can work on the Board.
16. As an Owner, I want to be told when no User has that email, or the User is already a Member, so that I can correct it.
17. As an Owner, I want to remove a Member, so that they can no longer see or change the Board.
18. As an Owner, I want a removed Member to be unassigned from every Card on the Board, including Archived cards, so that only Members are ever Assignees.
19. As a Member, I want people who are not Members to be unable to see or change the Board, so that our work stays private.
20. As a Member who is not the Owner, I want to do everything on the Board except manage Members and delete it, so that I am not blocked in daily work.

### Lists

21. As a Member, I want to see the Lists in their order, each with its number of Cards, so that I can read the state of the work at a glance.
22. As a Member, I want to add a List, so that the Board fits how we work.
23. As a Member, I want to rename a List from its menu, so that its name stays accurate.
24. As a Member, I want to move a List left or right from its menu, so that the order follows our process.
25. As a Member, I want to remove a List that has no Cards left in it, so that the Board stays tidy.
26. As a Member, I want to be stopped from removing a List that still has Cards, so that Cards never vanish by accident.

### Cards

27. As a Member, I want to add a Card with a title to any List, so that new work is captured.
28. As a Member, I want to open a Card and see all its fields, so that I understand the work.
29. As a Member, I want to edit a Card's title and description, so that they stay accurate.
30. As a Member, I want my changes in the card dialog to apply only when I press Save, so that I can change my mind.
31. As a Member, I want Cancel to discard everything I changed on the Card, so that nothing changes by accident.
32. As a Member, I want to drag a Card within its List, so that I can put the most important work first.
33. As a Member, I want to drag a Card to another List, so that the Board shows its progress.
34. As a Member, I want to see where a dragged Card will land, so that I drop it in the right place.
35. As a Member who is not using a mouse, I want to move a Card to another List with the list field in the card dialog, so that I can progress work by keyboard or touch.
36. As a Member, I want "Remove card" to take a Card off the Board at once and archive it, so that the Board shows only live work.
37. As a Member, I want to see the Archived cards of a Board with the List each was in, so that I can find one again.
38. As a Member, I want to restore an Archived card, so that a mistake can be undone.
39. As a Member, I want a restored Card to bring back its List if that List has been removed, so that restoring always works.

### Labels

40. As a Member, I want Cards to show their Labels with both colour and name, so that I can tell them apart without relying on colour.
41. As a new Board's Member, I want the Board to start with the five Labels from the design, so that I can use Labels at once.
42. As a Member, I want to put Labels on a Card and take them off, so that Cards are categorised correctly.
43. As a Member, I want to add a Label with a name and one of the set colours, so that the Board has the categories we need.
44. As a Member, I want to rename a Label, so that it says what we mean by it.
45. As a Member, I want to be stopped from giving two Labels on a Board the same name, so that colour is never the only difference between them.
46. As a Member, I want an added or renamed Label to be saved at once, even if I then cancel the card dialog, so that Board-wide changes do not depend on one Card.

### Due dates, Checklists and Assignees

47. As a Member, I want to set, change and clear a Card's Due date, so that deadlines are visible.
48. As a Member, I want an Overdue card to stand out and say "overdue", so that late work gets attention.
49. As a Member, I want a Card due today not to count as Overdue, so that the warning means the day has passed.
50. As a Member, I want to add, tick, rename and remove Checklist items, so that I can break work into steps.
51. As a Member, I want to see Checklist progress on the Card and in the dialog, so that I know how much is left.
52. As a Member, I want a completed Checklist to look different, so that I can spot finished work.
53. As a Member, I want to assign one or more Members to a Card and unassign them, so that it is clear who is on it.
54. As a Member, I want to see Assignees on the Card, so that I can find my own work and ask the right person.

### Filtering

55. As a Member, I want to filter Cards by text in the title or description, ignoring case, so that I can find a Card quickly.
56. As a Member, I want to select one or more Labels and see Cards that have any of them, so that I can focus on kinds of work.
57. As a Member, I want the text and Label filters to apply together, so that I can narrow further.
58. As a Member, I want to see which Label filters are selected, and to turn them off again, so that I never mistake a filtered Board for the whole one.

### Working together and reliability

59. As a Member, I want my changes still there after a reload and after a restart, so that I can trust the Board.
60. As a Member, I want a save to be refused when someone else has changed the Card meanwhile, so that I do not overwrite their work.
61. As a Member whose save was refused, I want to be told why, keep what I typed on screen, and reload when I am ready, so that I can redo my change.
62. As a Member, I want a drag to be refused when someone else has already moved or archived that Card, so that I do not undo their move.
63. As a Member, I want to see others' changes when I reload, so that I am working from the current Board.

### Running the application

64. As a developer, I want one command to start everything including the database, so that no other setup is needed.
65. As a developer, I want an empty database in Development to be seeded, so that there is something to try immediately.

## Implementation Decisions

### Stack and shape

- C# on .NET 10. Blazor WebAssembly with Fluent UI Blazor 5.1. PostgreSQL through EF Core, with EF Core migrations. .NET Aspire 17 orchestrates.
- One ASP.NET Core server serves both the Blazor app and its API from the same address.
- The parts are: the Aspire AppHost, the API server, the browser app, and a shared library holding the rules and the request and response types.
- The **rules** are plain functions with no database, HTTP or UI dependency, used by both the browser app and the API: Overdue, filtering, Checklist progress, placement of Cards and Lists, whether a List can be removed, Label name uniqueness and what each role may do. The current date is passed in, never read inside a rule.
- Migrations are applied when the server starts, followed by seeding in Development when the database is empty.
- The database keeps its data across restarts of the AppHost, which needs both persistent storage and a database password that stays the same.
- The AppHost must start on a clean machine that has only the .NET 10 SDK and Docker, so it must not depend on a trusted developer certificate.

### Sign-in and access

- ASP.NET Core Identity with Users in our own database, and a display name per User (ADR-0002).
- HttpOnly, SameSite cookie, marked Secure outside Development. No tokens in browser storage.
- Temporary lockout after repeated failed sign-ins.
- Anti-forgery protection on every request that changes data.
- The server enforces all access rules. Every request except sign-in requires a signed-in User. A Board request from a non-Member gets the same answer as for a Board that does not exist. Only the Owner may add or remove Members and delete the Board. The browser app only hides what the server would refuse.

### Data

- Entities: User, Board, membership (with the role Owner or Member), List, Card, Label, Label on Card, Assignee, Checklist item.
- A Board has exactly one Owner.
- Lists have an explicit order within a Board, and Cards within a List.
- A Due date is a calendar date with no time and no time zone.
- A Label's name is unique within its Board, ignoring case. Its colour is one of the five in the design, is chosen when the Label is added and does not change.
- Nothing is destroyed (ADR-0001): Cards are archived, Lists removed, Boards deleted and Checklist items removed by marking them.

### API contract

The API covers these operations:

- **Session:** sign in, sign out, get the current User.
- **Boards:** list my Boards, create, get one with its Lists, Cards, Labels and Members, delete.
- **Members:** add by email, remove.
- **Lists:** add, rename, move left or right, remove.
- **Cards:** add, get, save, move, archive, list archived, restore.
- **Labels:** add, rename.

### Conflicting changes

- A Card has a version. It changes when the Card's title, description, Due date, Checklist, Labels, Assignees, List or archived state changes. It does not change when the Card is reordered within its List, or when a Label is renamed.
- Saving or removing a Card from the card dialog sends the version the dialog opened with. The server refuses the request if it is out of date.
- Saving sends the whole card dialog as one change, so it is applied completely or not at all.
- A drag sends the List the User saw the Card in. The server refuses it if the Card is no longer there or has been archived.
- After a refused save the dialog keeps the User's input and offers Reload. After a refused drag the User is told and can reload the Board.

### Interface

- Follow the layout, colours and wording of the screenshots. The interface is in English, with dates shown like "30 Dec".
- Use a Fluent UI component for every interactive element the library has one for, including drag and drop if 5.1 provides it.
- Desktop first, working down to a width of 1024 pixels, in current Chrome, Edge and Firefox. Lists scroll sideways when they do not fit.
- The "Members" button opens a dialog listing Members. The Owner can add and remove Members there.
- An "Archived cards" button beside "Members" shows each Archived card's title and former List, with a Restore button. A Card is restored before it can be opened.
- A List's "⋯" menu offers Rename, Move left, Move right and Remove.
- A restored Card goes to the bottom of its List. A List brought back this way becomes the last List.
- With a filter on, a dragged Card lands just above the Card it is dropped on. The filter is not saved.
- "Today", for Overdue, is the date in the viewer's browser.
- A new Board starts with no Lists and with the Labels Content, Design, Development, Marketing and Research.
- Seeded Cards: "Design the pricing page" gets the description and Checklist items shown in the card screenshot. Other seeded Checklist items get invented names that match the counts in the seed data.

## Testing Decisions

A good test exercises behaviour that a User or caller can observe, through a public interface, and does not depend on how the code is arranged inside. It should survive a refactoring that keeps behaviour the same.

There are two agreed seams:

1. **The HTTP API against a real PostgreSQL database** (the main seam). Integration tests run the server against a disposable database container, sign in as seeded or test Users and send requests as the browser app does. They cover sign-in and access by role, Members, Lists, Cards, Labels, archiving and restoring, List removal, Board deletion, conflicting changes, and that migrations apply to an empty database. At least one such test is required.
2. **The public functions of the rules**, with unit tests and no database. Overdue (yesterday, today, tomorrow, no Due date), filtering (text, several Labels, both together), Checklist progress, placement (including with a filter on), List removal, Label name uniqueness and role permissions.

There is no prior art, as the repository has no code yet.

No browser tests: the product owner has a separate automated check. The screens are still to be tried by hand in a real browser while building, including dragging, the card dialog and the `data-testid` attributes, and that data survives a restart.

## Out of Scope

- Self-registration, password reset, sending email, external sign-in and a separate identity server.
- Reordering a Card within its List without a mouse. `TASK.md` asks for the same move without a mouse; the product owner decided that the list field in the card dialog is enough.
- Dragging Lists.
- Phone layouts, dragging by touch, widths under 1024 pixels and Safari.
- Live updates of other people's changes.
- Renaming Boards and restoring Deleted boards.
- Deleting Labels and custom colours.
- Permanent deletion of anything.
- More than one Checklist per Card, reordering Checklist items, and Assignees or Due dates on them.
- Reminders and notifications.
- Saving filters.
- Transferring ownership, and Members leaving a Board on their own.
- Browser tests.

## Further Notes

- `TASK.md` asks that any place where a Fluent UI component is not used, although the library has one, is reported with the reason in the final message.
- Without self-registration, no one can sign in outside Development until a way to create Users is added.

### Defaults chosen while writing this spec

These were not discussed. Change any that are wrong.

- Names of Boards, Lists and Labels, and Card titles, are required. Board and List names need not be unique.
- The overview orders Boards by name. Archived cards are shown newest first.
- Label filters are in alphabetical order. A Card shows its Labels in the order they were put on it.
- A List's count shows the Cards currently visible.
- Moving a Card to another List from the dialog puts it at the bottom.
- "Delete board" is on the Board page and only the Owner sees it.
- "Remove card" is also refused when the dialog is out of date.

## Comments

Implemented on branch `task-board`, including the fixes from code review.
