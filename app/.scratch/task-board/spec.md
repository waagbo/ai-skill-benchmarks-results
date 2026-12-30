# Spec: Task board

Status: resolved

`TASK.md` is the original brief. This spec adds the product owner's later decisions, and where the two differ, this spec wins. The verification contract and seed data in `TASK.md` apply unchanged and must match exactly. The screenshots in `reference/` show the intended design. Terms follow `GLOSSARY.md`.

## Problem Statement

A small team needs to see what work there is, who is doing it, how far it has come and what is late. Without a shared place for this, work gets forgotten or done twice, Due dates slip unnoticed, and the only way to learn the state of things is to ask.

## Solution

A web application in the style of Trello. Members organise Cards in Lists on a Board and move the Cards as the work progresses. A Card shows its Labels, Due date, Checklist progress and Assignees at a glance. Members can filter what they see, and only Members can see or change a Board. Nothing of value is erased: a removed Card can be restored.

## User Stories

### Signing in

1. As a User, I want to sign in with my email and password, so that I can reach my Boards.
2. As a User, I want a failed sign-in to tell me it failed without saying whether the email exists, so that outsiders learn nothing.
3. As a User, I want sign-in to lock for a few minutes after repeated wrong passwords, so that nobody can guess my password.
4. As a User, I want to stay signed in when I reload, so that I don't have to sign in again and again.
5. As a User, I want to sign out, so that the next person at my computer can't act as me.
6. As a User, I want to be signed out after a long idle period, so that a forgotten session doesn't stay open.
7. As a visitor who isn't signed in, I want to get only the sign-in page, so that no work is exposed.

### Boards

8. As a User, I want to see the Boards I belong to after signing in, so that I can choose where to work.
9. As a User with no Boards, I want an empty overview that lets me create one, so that I can get started.
10. As a User, I want to create a Board by giving it a name, so that my team has a place for its work.
11. As a User, I want to become the Owner of a Board I create, so that I can decide who joins it.
12. As a User, I want to open a Board from its tile, so that I can work on it.
13. As an Owner, I want to delete a Board after confirming, so that finished work no longer clutters anyone's overview.
14. As an Owner, I want a Deleted board's content to be kept, so that a mistake destroys nothing.

### Members

15. As a Member, I want to see who belongs to the Board, so that I know who can see our work.
16. As an Owner, I want to add a Member by typing the email address of an existing User, so that they can join.
17. As an Owner, I want to be told when no User has that email or that person is already a Member, so that I can correct it.
18. As an Owner, I want to remove a Member, so that they lose access at once.
19. As an Owner, I want a removed Member to be unassigned from the Board's Cards, so that no Card names someone who can't see it.
20. As a Member who isn't the Owner, I want no controls for managing Members or deleting the Board, so that I'm not offered what I can't do.
21. As a Member, I want the Board hidden from everyone else, so that our work stays private.

### Lists

22. As a Member, I want to see the Lists in a fixed order with their number of Cards, so that I can read the flow of work.
23. As a Member, I want to add a List, so that the Board matches how we work.
24. As a Member, I want to rename a List, so that its name stays accurate.
25. As a Member, I want to move a List left or right, so that the order matches our process.
26. As a Member, I want to be told when a List name is already taken, so that two Lists aren't confused.
27. As a Member, I want to remove a List that has no Cards, so that unused Lists don't take up room.
28. As a Member, I want to be told why a List with Cards can't be removed, so that I know to move or remove them first.

### Cards

29. As a Member, I want to add a Card to any List, so that new work is captured where it belongs.
30. As a Member, I want to open a Card and see all of it, so that I understand the work.
31. As a Member, I want to edit a Card's title and description, so that they stay accurate.
32. As a Member, I want my changes to a Card held until I press Save, so that half-finished edits don't reach others.
33. As a Member, I want Cancel or Esc to discard my changes, so that I can back out.
34. As a Member, I want to be told when someone else changed the Card since I opened it, so that I don't overwrite their work.
35. As a Member, I want to reload the Card after that message, so that I can redo my change on the latest version.

### Removing and restoring

36. As a Member, I want to remove a Card with one click, so that the Board shows only current work.
37. As a Member, I want to see the Archived cards with their title and old List, so that I can find one again.
38. As a Member, I want to restore an Archived card to the bottom of its old List, so that a removal can be undone.
39. As a Member, I want to choose a List when the old one no longer exists, so that I can still restore the Card.

### Moving

40. As a Member, I want to drag a Card within a List, so that I can order the work.
41. As a Member, I want to drag a Card to another List, so that it reflects progress.
42. As a Member, I want to see where a dragged Card will land, so that I drop it in the right place.
43. As a Member who doesn't use a mouse, I want to move a Card to another List with the List field in the Card dialog, so that I can report progress.
44. As a Member dragging on a filtered Board, I want the Card to land just before the visible Card I drop it above, so that the result matches what I see.

### Labels

45. As a Member, I want each Board to have its own Labels, starting with a useful set, so that they fit our work.
46. As a Member, I want to put Labels on a Card and take them off, so that Cards are categorised.
47. As a Member, I want to add a Label with a name and one of the design's colours, so that I can categorise new kinds of work.
48. As a Member, I want to rename a Label, so that its name stays meaningful everywhere it is used.
49. As a Member, I want every Label to show its name as well as its colour, so that I can tell Labels apart without relying on colour.

### Due dates

50. As a Member, I want to set, change and clear a Due date, so that we know when work is expected.
51. As a Member, I want Cards to show their Due date, so that I can plan.
52. As a Member, I want Overdue Cards to stand out and say so in words, so that late work is noticed.
53. As a Member, I want a Card to become Overdue only the day after its Due date by my own calendar, so that I have the whole day.

### Checklists and Assignees

54. As a Member, I want to add Checklist items to a Card, so that I can break the work into steps.
55. As a Member, I want to tick and untick a Checklist item, so that progress is recorded.
56. As a Member, I want to rename a Checklist item, so that I can correct it.
57. As a Member, I want to remove a Checklist item, so that a mistake doesn't count towards progress.
58. As a Member, I want to see Checklist progress on the Card and in its dialog, with a finished Checklist looking different, so that I know how far the work has come.
59. As a Member, I want to assign Members to a Card and unassign them, so that responsibility is clear.
60. As a Member, I want to see the Assignees on a Card, so that I know whom to ask.

### Filtering

61. As a Member, I want to filter Cards by text in their title or description, so that I can find one quickly.
62. As a Member, I want to select several Labels and see Cards with any of them, so that I can focus on some kinds of work.
63. As a Member, I want text and Label filters to apply together, so that I can narrow down further.
64. As a Member, I want a Board to open unfiltered, so that I don't overlook Cards.

### Keeping work and running the app

65. As a Member, I want every change stored on the server, so that it is still there after a reload or a restart.
66. As a Member, I want to see other Members' changes when I reload, so that I work from the current state.
67. As a Member, I want the application to work on a desktop window 1024 pixels wide in current Chrome, Edge and Firefox, so that I can use my usual computer.
68. As a developer, I want one command to start everything, so that no other setup is needed beyond the .NET 10 SDK and Docker.
69. As a developer, I want an empty database seeded in `Development`, so that there is something to try at once.

## Implementation Decisions

### Stack

- C# on .NET 10, Blazor WebAssembly with Fluent UI Blazor 5.1, PostgreSQL with EF Core migrations, .NET Aspire 17.
- Every interactive element for which Fluent UI has a component uses that component. Any deviation is reported, with its reason, in the implementer's final message.

### Modules

- **AppHost:** starts PostgreSQL and the web server. The server answers on `http://localhost:5080` and runs in `Development`. The database keeps its data between runs.
- **Web server:** serves the client and its API from the same address. Owns sign-in, authorisation and persistence, applies migrations at startup and seeds.
- **Client:** the Blazor WebAssembly application.
- **Rules:** a module with no input or output, used by both server and client. It decides whether a Card is Overdue, whether it matches a filter, what its Checklist progress is, how a move reorders a List, whether a name is valid, what each role may do and whether a List can be removed.
- **Contracts:** request and response types shared by server and client.

### Sign-in and security

- ASP.NET Core Identity with Users in the application's own database. No external provider and no identity server.
- The session is a cookie that is `HttpOnly`, `SameSite=Strict` and `Secure` when served over HTTPS. No token is kept in browser storage. The session ends after 8 idle hours.
  - Why: many WebAssembly applications use bearer tokens, but a token that page scripts can read can be stolen by an injected script. With one address for client and API, a cookie needs no extra setup.
- Every state-changing request, including sign-in, requires an anti-forgery token.
- Five wrong passwords lock sign-in for that User for 5 minutes. Wrong password, unknown email and locked all give the same message.
- Without a session, only the client's own files and what the sign-in page needs are reachable. No anonymous health or API description endpoints.
- Security headers: a content security policy that limits scripts to the application's own address (allowing what WebAssembly needs), no framing and no content-type sniffing.

### Authorisation

- Every request about a Board checks membership as it stands at that moment.
- A non-Member, and anyone asking for a Deleted board, gets "not found".
- A List, Card or Label is reachable only through the Board it belongs to.
- Only the Owner adds or removes Members and deletes the Board. Any Member does everything else.
- A Board has exactly one Owner, who cannot be removed or replaced.

### Data

- **User:** email and name.
- **Board:** name, whether deleted.
- **Membership:** Board, User, role (Owner or Member).
- **List:** Board, name, position, whether removed.
- **Card:** List, title, description, Due date (a date without a time), position, whether archived, version.
- **Label:** Board, name, colour from the five in the design.
- **Card Labels** keep the order in which they were put on the Card. **Assignees** must be Members.
- **Checklist item:** Card, text, whether ticked, position. A Card has one Checklist.
- Boards, Lists and Cards are never erased, only marked. An Archived card keeps the link to its old List, even a removed one.
  - Why: the product owner requires that nothing is deleted permanently. Checklist items are the one exception and are really removed.
- List names are unique among a Board's current Lists, and Label names within a Board, ignoring case.

### API

- **Session:** get an anti-forgery token, sign in, sign out, get the current User.
- **Boards:** list mine, create, get one (Lists, current Cards with what the Board page shows and filters on, Labels, Members), delete.
- **Members:** add by email, remove.
- **Lists:** add, rename, move left or right, remove.
- **Cards:** add, get, save, move, archive, list archived, restore (with an optional List).
- **Labels:** add, rename.
- **Failures:** not signed in (401), Owner only (403), not found (404), invalid input (400), and stale version or a change the current state forbids, such as a taken name or a List with Cards (409). The client shows a readable message.

### Saving a Card and conflicts

- Save sends the whole Card, including its List, with the version the dialog opened with. A stale version is refused and nothing changes. The dialog says that someone else changed the Card and offers to reload, which discards the draft.
- The version rises only when that Card itself changes: save, move, archive, restore or unassignment because a Member was removed. Other Cards shifting around it does not count, so the version is the application's own and not the database's row version.
- If the List field changed, the Card goes to the bottom of that List. Otherwise its position stays.
- Adding or renaming a Label changes the Board, so it takes effect at once, whether the dialog is then saved or cancelled.

### Moving a Card

- A move says "into this List, before this Card" or "at the end of this List", never a numeric index. This works on a filtered Board and after others' changes.
- If the Card to land before is no longer in that List, the move is refused and the client reloads the Board.
- A drag does not check the Card's version. Simultaneous moves must still leave every List with one consistent order.

### Dates

- Due dates are stored and sent as dates. The client decides Overdue from the browser's local date. A Card is Overdue in any List, even with a finished Checklist.
- Seeded Due dates are relative to the server's local date on the day of seeding.

### Screens

Match the screenshots. Screens they don't show (sign-in, overview, Members, Archived cards) follow the same style.

- **Top bar:** application name, the User's initials, sign out.
- **Board header:** Board name, Member initials, Members button, Archived cards button, Label filter chips in name order, text filter. The Owner also has a board menu with Delete board.
- **List:** name, number of Cards (not affected by the filter) and a menu with Rename, Move left, Move right and Remove. Remove is unavailable, with an explanation, while the List has Cards. Lists themselves are not dragged.
- **Card:** Labels, title, Due date ("30 Dec"), Checklist progress ("3 of 5") and Assignee initials. Names behind initials are available to screen readers and on hover.
- **Card dialog:** title, description and Checklist with a progress bar; List, Due date, Labels and Assigned to; Remove card, Cancel, Save. "Add a label" opens a picker where Labels are ticked on and off, added and renamed. "Assign a member" picks among Members.
- **Members:** everyone sees the Members and their role. The Owner can also add and remove.
- **Confirmation:** deleting a Board asks first. Remove card does not, because it can be undone.
- **Restore:** if the Board has no Lists, a Card can be restored once one has been added.

### Validation and seeding

- Board, List, Card and Label names and Checklist item texts must not be empty and hold at most 200 characters. A description holds at most 10,000. The server validates all input.
- Seeding happens only in `Development` and only into an empty database. *Website relaunch* gets the five Labels. The description and Checklist item texts of *Design the pricing page* come from `reference/card.png`. Other item texts are made up to give the stated counts.

## Testing Decisions

A good test drives a public seam and checks what a caller can observe. It does not depend on tables, internal classes or how the client is built, so it survives a rewrite of the insides.

There are two seams:

1. **The HTTP API**, hosted in the test process against a real, throwaway PostgreSQL in a container, with migrations applied. This is the main seam. Cover: nothing is reachable without a session; non-Members get "not found", including by another Board's Card or List identifiers; Owner-only actions; saved changes can be read back; a stale save is refused and changes nothing; moves give the right order; archive and restore, including after the old List is removed; a List with Cards can't be removed; removing a Member unassigns them; a Deleted board disappears.
2. **The Rules module**, with unit tests and no database: Overdue (the day before, of and after the Due date), filter matching, Checklist progress, reordering, name validation, role permissions and List removal.

There are no browser tests: the product owner has their own check for that. Drag and drop, the `data-testid` attributes and the look of the screens therefore have no automated test here. Whoever implements must run the application and try them before calling the work done.

There is no earlier code, so there are no existing tests to copy.

## Out of Scope

- Self-registration, password reset, sending email, external sign-in.
- Comments, attachments, activity log, notifications, reminders.
- Live updates between browsers.
- Phones, tablets and windows narrower than 1024 pixels; other languages.
- Renaming Boards, restoring Deleted boards, leaving a Board, transferring ownership.
- Dragging Lists, and reordering Cards within a List without a mouse.
- Custom Label colours, changing a Label's colour, deleting Labels.
- More than one Checklist per Card; Assignees or dates on Checklist items.
- Saving the filter.
- Browser tests.

## Further Notes

- **Narrower than the brief:** `TASK.md` asks that the same move as dragging is possible without a mouse. The product owner decided that the List field is enough, so without a mouse a Card can go to the bottom of another List but cannot be reordered.
- **Beyond the brief:** archive and restore, deleting a Board, removing a List, and adding and renaming Labels.
- **Startup risks to check early:** a second start must work against the data from the first, which needs a database password that stays the same between runs. The first start on a clean machine must not ask for any extra step, such as trusting a certificate.
- **Deployment:** local use is plain HTTP, as the brief requires. A real deployment would need HTTPS and a way to create Users.
