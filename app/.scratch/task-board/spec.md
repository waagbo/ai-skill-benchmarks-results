# Spec: Task board

Status: ready-for-agent

Read this together with `TASK.md` and the screenshots in `reference/`. `TASK.md` is authoritative for the technology table, the verification contract (start command, address, `data-testid` table) and the seed data, which must match exactly. This spec records what was decided on top of it. Where the two differ, the difference is listed under Further Notes. Terms are defined in `GLOSSARY.md`.

## Problem Statement

A small team needs one shared place to see what work there is, who is doing it, how far it has got and what is late. They want to organise work as Cards in Lists on a Board and move the Cards as the work progresses, without their Board being visible to anyone who is not on it.

## Solution

A web application in the style of Trello. A User signs in with email and password, sees their Boards and opens one. The Board shows Lists of Cards that can be dragged between positions. Each Card shows its Labels, Due Date, Checklist progress and Assignees, and opens a dialog for editing. The Board can be filtered by text and Label. Everything is stored on the server and survives reloads and restarts.

## User Stories

### Signing in

1. As a User, I want to sign in with my email and password, so that I can reach my Boards.
2. As a User, I want a clear message when sign-in fails, so that I know to try again.
3. As a User, I want to sign out, so that nobody else can use my session on this computer.
4. As a User, I want to stay signed in when I reload the page, so that I do not have to sign in again and again.
5. As a User, I want repeated wrong passwords to be slowed down or locked out for a while, so that my password is hard to guess.
6. As a person who is not signed in, I see only the sign-in page, so that no data is exposed.

### Board overview

7. As a User, I want to see the Boards I am a Member of, so that I can open the one I need.
8. As a User, I want to create a Board with a name, so that I can start organising new work.
9. As a User, I want to be the Owner of a Board I create, so that I control who is on it.
10. As a User with no Boards, I want to be able to create my first one, so that I am not stuck on an empty page.

### Members

11. As a Member, I want to see who is on the Board, so that I know who can see it.
12. As an Owner, I want to add a Member by typing the email address of an existing User, so that they can work on the Board.
13. As an Owner, I want to be told when no User has that email address, so that I can correct it.
14. As an Owner, I want to remove a Member, so that they can no longer see or change the Board.
15. As an Owner, I want a removed Member to be unassigned from the Board's Cards, so that Cards show only current Members.
16. As an Owner, I want to delete a Board after confirming, so that finished work no longer clutters the overview.
17. As a User who is not a Member, I cannot see or change a Board, even with its address, so that Boards stay private.

### Lists

18. As a Member, I want to see the Lists in their order with a Card count, so that I get an overview.
19. As a Member, I want to add a List, so that the Board matches how we work.
20. As a Member, I want to rename a List, so that its name stays accurate.
21. As a Member, I want to move a List left or right from its `…` menu, so that the order matches our process.
22. As a Member, I want to remove a List that has no Cards, so that unused Lists do not linger.
23. As a Member, I want to be told why a List with Cards cannot be removed, so that I know to move them first.

### Cards and moving

24. As a Member, I want to add a Card with a title to any List, so that I can capture work quickly.
25. As a Member, I want to drag a Card to another position in its List, so that I can show priority.
26. As a Member, I want to drag a Card to another List, so that I can show progress.
27. As a Member, I want to see where a dragged Card will land, so that I drop it in the right place.
28. As a Member who does not use a mouse, I want to move a Card to another List with the List field in the Card dialog, so that I can show progress.
29. As a Member who does not use a mouse, I want to reach Cards and controls with the keyboard, so that I can work with the Board.
30. As a Member, I want to be told when a move fails and see the Board as it really is, so that I am not misled.

### Card dialog

31. As a Member, I want to open a Card and see all its fields, so that I understand the work.
32. As a Member, I want to edit the title and description, so that the Card says what needs doing.
33. As a Member, I want to set, change or clear the Due Date, so that the team knows when it is needed.
34. As a Member, I want to add and remove Labels on a Card, so that it is categorised.
35. As a Member, I want to assign and unassign Members, so that it is clear who is doing the work.
36. As a Member, I want to add, tick, rename and remove Checklist Items, so that I can break work into steps.
37. As a Member, I want to see Checklist progress as a bar and a count, so that I know how much is left.
38. As a Member, I want my changes applied only when I press Save, so that I can change my mind.
39. As a Member, I want Cancel to discard my changes, so that nothing changes by accident.
40. As a Member, I want my Save refused when someone else has changed or moved the Card since I opened it, so that I do not overwrite their work.
41. As a Member whose Save was refused, I want to be told why and to reload the Card, so that I can redo my change on the current version.

### Archived Cards

42. As a Member, I want to remove a Card from the Board, so that it no longer takes up space.
43. As a Member, I want to see the Board's Archived Cards, so that I can find something that was removed.
44. As a Member, I want to restore an Archived Card to the bottom of its List, so that a mistake is easy to undo.
45. As a Member restoring a Card whose List has been removed, I want to pick another List, so that I can still get it back.

### Labels

46. As a Member, I want Cards to show Labels as coloured chips with their names, so that I can tell them apart without relying on colour.
47. As a Member, I want to add a Label with a name and one of the reference colours, so that the Board has the categories we need.
48. As a Member, I want to rename a Label and have every Card show the new name, so that categories stay accurate.

### Due Dates, progress and people

49. As a Member, I want Cards to show their Due Date, so that I can plan.
50. As a Member, I want Overdue Cards to stand out in colour and with the word "overdue", so that I notice them.
51. As a Member, I want Cards to show Checklist progress, with a completed Checklist looking different, so that I see what is nearly done.
52. As a Member, I want Cards to show the initials of their Assignees, with full names available, so that I see who is on what.

### Filtering

53. As a Member, I want to filter Cards by text in the title or description, so that I can find one quickly.
54. As a Member, I want to filter by one or more Labels, seeing Cards with any of them, so that I can focus on a kind of work.
55. As a Member, I want text and Label filters to apply together, so that I can narrow down further.
56. As a Member, I want to clear the filter and see everything again, so that nothing seems lost.

### Persistence, screens and running

57. As a Member, I want my changes to be there after a reload and after a server restart, so that I can trust the Board.
58. As a Member, I want to see other people's changes when I reload, so that I am working from current information.
59. As a Member, I want the application to work on screens down to 1024 pixels wide in current Chrome, Edge and Firefox, so that I can use my own computer.
60. As a developer, I want one command to start everything including the database, with seed data in `Development`, so that I can try it at once.
61. As a developer, I want a short README on starting the application and how it is structured, so that I can find my way around.

## Implementation Decisions

### Architecture

- Blazor WebAssembly client with its own HTTP JSON API. One ASP.NET Core application serves both from the same address, so no CORS is needed.
- PostgreSQL, with the schema managed by EF Core migrations. Aspire starts the database and the application.
- Versions confirmed as published: .NET 10 SDK, Fluent UI Blazor 5.1.0, Aspire 17.0.x.
- The domain rules live in a part with no dependency on the database or the UI, usable by both server and client: Overdue, move placement, filter matching and Checklist progress.
- The server enforces every permission and validation. The client only mirrors them.
- Data must survive restarts of the AppHost: the database needs a persistent volume and a database password that stays the same between runs.
- In `Development`, migrations are applied at startup and seed data is inserted only when the database is empty.

### Sign-in and security

- ASP.NET Core Identity, with Users and password hashes in our own database.
- Cookie session: HttpOnly, SameSite=Strict and Secure where served over HTTPS (it must still work on `http://localhost:5080`). No tokens in browser storage.
- Anti-forgery protection on all state-changing requests, including sign-in and sign-out.
- Lockout after repeated failed sign-ins. The failure message does not reveal whether the email exists.
- Every API endpoint except sign-in requires a signed-in User. A Board the User is not a Member of answers as if it did not exist.

### Model

- A Board has Members, Lists and Labels. Each membership is Owner or ordinary Member, with exactly one Owner per Board.
- Lists and Cards have an explicit order.
- A Card has a title, description, optional Due Date (a date with no time), Labels, Assignees (Members only), one Checklist, a version and an archived state.
- Nothing is deleted permanently. Removing a Card, removing a List and deleting a Board all mark the record and hide it.
- List names and Label names are unique within their Board. Titles and names are required.

### Behaviour and API contracts

- A move request names the target List and the Card to place it before, or the end of the List. Dropping on a filtered Board places the Card before the visible Card it was dropped on.
- Saving the Card dialog sends the whole Card with the version it was read at. If the version is stale, the server answers with a conflict and changes nothing.
- The version changes when the Card's content or List changes, including archiving. It does not change when other Cards shift around it.
- Changing the List in the dialog puts the Card at the bottom of the new List. Leaving it unchanged keeps the Card's position.
- "Remove card" archives at once, without confirmation. Deleting a Board asks for confirmation.
- Only the Owner can add or remove Members or delete the Board. The Owner cannot be removed.
- There are no live updates.

### User interface

- Follow the reference screenshots. Use a Fluent UI component for every interactive element the library has one for, including the date field and selects where the screenshot looks native. Report any deviation, with the reason, in the final message of the build.
- The five Label colours are those in the reference design: Content, Design, Development, Marketing and Research. There are no custom colours.
- A new Board starts with no Lists and with those five Labels.
- A Card is Overdue when its Due Date is earlier than today's date in the viewer's browser. This applies in every List, whatever the Checklist says.
- The filter is kept in the client and is not saved.

## Testing Decisions

A good test checks behaviour that can be observed from outside: a request and its response, or a rule's input and output. It does not assert on internal classes, database tables or markup, and it survives a refactor. The User confirmed these two seams.

1. **HTTP API against a real PostgreSQL database in Docker** (main seam). Tests sign in as a User and use the API as the client does. Cover: access for signed-out Users, non-Members, Members and the Owner; anti-forgery; moving and ordering; archiving and restoring; refusing a stale Save; List removal rules; and data still being there after the application restarts.
2. **Domain rules as unit tests.** Cover: Overdue around today, move placement, filter matching and Checklist progress.

There are no browser tests; the User has their own check for the verification contract. The screens, drag and drop and the `data-testid` attributes should still be tried by hand in the running application.

There is no prior art: the repository has no code yet.

## Out of Scope

- Self-registration, password reset, sending email, external sign-in and a separate identity server.
- Renaming Boards, restoring deleted Boards or removed Lists, and removing Labels.
- Custom Label colours.
- Reminders and live updates.
- Saved filters.
- Several Checklists per Card, and assignees or dates on Checklist Items.
- Comments, attachments, activity history and touch or mobile layouts.
- Browser tests.
- Anything else not in `TASK.md` or this spec.

## Further Notes

**Difference from `TASK.md`.** `TASK.md` says the move made by dragging is possible without a mouse, both within and between Lists. The product owner decided that the List field in the Card dialog is enough. Keyboard users therefore cannot reorder Cards within a List.

**Additions beyond `TASK.md`, requested by the product owner:** Archived Cards and restoring them, deleting a Board, removing an empty List, adding and renaming Labels, and refusing stale Saves.

**Assumptions.** These fill gaps and were not explicitly confirmed. The first six were put to the product owner and not objected to.

1. Archived Cards do not stop a List from being removed.
2. Deleted Boards and removed Lists are kept but have no restore screen.
3. New Boards start with no Lists and five Labels; List and Label names are unique within a Board.
4. A Board has one Owner who cannot be replaced; removing a Member unassigns them.
5. "Today" is the date in the viewer's browser.
6. Any Member can view and restore Archived Cards.

The next two were added while writing this spec:

7. The List's Card count is the total, not the number that match the filter.
8. Sign-in locks out temporarily after repeated failures.
