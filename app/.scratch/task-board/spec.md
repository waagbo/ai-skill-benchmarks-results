# Spec: Task board

Status: resolved

This spec combines `TASK.md` with decisions made by the product owner. Where they differ, this spec says so.

- The **Technology** table, **Verification contract** and **Seed data** in `TASK.md` apply exactly as written.
- The screenshots in `reference/` show the intended look and layout.
- Terms are defined in `GLOSSARY.md`. Decision records are in `docs/adr/`.

## Problem Statement

A small team needs one shared place that shows what work there is, how far each piece has come, who is doing it and when it is due. Without it, people lose track of work, miss due dates and overwrite or duplicate each other's effort.

## Solution

A web application in the style of Trello. A **User** signs in and sees their **Boards**. A board has **Lists** of **Cards**. **Members** move cards as the work progresses and keep each card's title, description, **Labels**, **Due date**, **Checklist** and **Assignees** up to date. Everything is stored on the server, only members can see a board, nothing is permanently deleted, and nobody's change to a card is silently overwritten.

## User Stories

### Signing in

1. As a user, I want to sign in with my email and password, so that only I can act in my name.
2. As a user, I want a clear message when sign-in fails, so that I know to try again.
3. As a user, I want sign-in to be blocked for a while after repeated failures, so that my password cannot be guessed.
4. As a user, I want to sign out, so that nobody else can use my session on this computer.
5. As a user, I want to be signed out after a period of inactivity, so that an unattended computer does not stay open.
6. As a visitor who has not signed in, I want every page to lead me to the sign-in page, so that I know what to do.
7. As a team, we want nothing but the sign-in page to be available without signing in, so that our work stays private.

### Board overview

8. As a user, I want to see the boards I belong to after signing in, so that I can open the right one.
9. As a user, I want to create a board by giving it a name, so that my team can start organising work.
10. As a user who creates a board, I want to become its **Owner**, so that I can decide who joins.
11. As a user who creates a board, I want it to start with the five labels from the reference design and no lists, so that I can shape it myself.
12. As a user with no boards, I want the overview to show how to create one, so that I am not left at a dead end.
13. As a user, I want to open a board from its tile, so that I can work on it.

### Members

14. As a member, I want to see who belongs to a board, so that I know who I am working with.
15. As an owner, I want to add a member by typing the email address of an existing user, so that a colleague can join.
16. As an owner, I want to be told when no user has that email address, so that I can correct it.
17. As an owner, I want to be told when that user is already a member, so that I do not add them twice.
18. As an owner, I want to remove a member, so that they can no longer see or change the board.
19. As an owner, I want a removed member to be unassigned from the board's cards, so that no card points to someone who cannot see it.
20. As a member who is not the owner, I want the member list without controls for adding or removing, so that the roles are clear.
21. As a member, I want people who are not members to be unable to see or change the board by any route, so that our work is private.

### Deleting a board

22. As an owner, I want to delete a board, so that finished or mistaken boards disappear for everyone.
23. As an owner, I want to confirm before a board is deleted, so that a misclick does not take it away.
24. As a team, we want a deleted board's data to be kept, so that nothing is permanently lost.

### Lists

25. As a member, I want to add a list, so that the board can reflect how we work.
26. As a member, I want to rename a list, so that its name stays accurate.
27. As a member, I want to move a list left or right from its menu, so that the lists are in the order of our process.
28. As a member, I want to remove a list that has no cards left in it, so that mistakes and unused stages can be cleared away.
29. As a member, I want to be told why a list with cards cannot be removed, so that I know to move or archive its cards first.
30. As a member, I want to see how many cards each list shows, so that I can spot where work piles up.

### Cards

31. As a member, I want to add a card to any list by giving it a title, so that new work is captured quickly.
32. As a member, I want to open a card and see all its fields, so that I understand the work.
33. As a member, I want to edit a card's title and description, so that they stay accurate.
34. As a member, I want my edits to take effect only when I press Save, so that I can try things safely.
35. As a member, I want Cancel or Escape to discard my edits, so that I can back out.
36. As a member, I want a click outside the card dialog to do nothing, so that I do not lose edits by accident.
37. As a member, I want to choose the card's list in the dialog, so that I can move it without a mouse.

### Moving cards

38. As a member, I want to drag a card to another place in its list, so that the most important work is on top.
39. As a member, I want to drag a card to another list, so that the board shows its progress.
40. As a member, I want to see where a dragged card will land, so that I drop it in the right place.
41. As a keyboard user, I want to move a card to another list without a mouse, so that I can do my work.
42. As a member, I want a card's new place to still be there after a reload, so that the whole team sees it.

### Labels

43. As a member, I want cards to show their labels in colour with their names, so that I can tell them apart even without colour.
44. As a member, I want to add a label to a card and take it off again, so that the card is grouped correctly.
45. As a member, I want to create a label with a name and one of the reference colours, so that the board fits our work.
46. As a member, I want to rename a label, so that every card using it shows the new name.
47. As a member, I want to be stopped from giving two labels the same name, so that labels stay distinguishable.

### Due dates, progress and people

48. As a member, I want to set, change and clear a card's due date, so that deadlines are visible.
49. As a member, I want cards to show their due date, so that I can plan.
50. As a member, I want overdue cards to stand out and to say "overdue", so that I notice them.
51. As a member, I want to add, tick, untick, rename and remove checklist items, so that I can break the work into steps.
52. As a member, I want a card to show how many checklist items are done, so that I see progress without opening it.
53. As a member, I want a completed checklist to look different, so that I can see what is ready.
54. As a member, I want to assign one or more members to a card and unassign them, so that it is clear who does the work.
55. As a member, I want cards to show who is assigned, so that I can find my own work.

### Filtering

56. As a member, I want to filter cards by text in their title or description, so that I can find a card quickly.
57. As a member, I want to filter by one or more labels and see cards with any of them, so that I can focus on kinds of work.
58. As a member, I want text and label filters to apply together, so that I can narrow the view further.
59. As a member, I want to see which label filters are on, so that I am not confused by hidden cards.
60. As a member, I want dragging to work while a filter is on, so that I can reorder what I am looking at.

### Archive

61. As a member, I want **Remove card** to archive the card, so that it leaves the board without being lost.
62. As a member, I want to see the archived cards of a board and the list each came from, so that I can find one again.
63. As a member, I want to restore an archived card, so that I can undo a removal.

### Working together

64. As a member, I want to be told when someone else has changed a card I am saving or removing, so that I do not overwrite their work.
65. As a member, I want to keep seeing what I typed when a save is refused, so that I can copy it before reloading.
66. As a member, I want to reload the card after a refused save, so that I can work from the current version.
67. As a member, I want a drag to be refused if the card has since been moved to another list or archived, so that I do not undo a colleague's move.
68. As a member, I want a failed change to be reported and the screen to show what is actually stored, so that I am never misled.
69. As a member, I want my changes to still be there after a reload and after a restart, so that I can rely on the board.

### Running the application

70. As a developer, I want one command to start everything including the database, so that no setup is needed.
71. As a developer, I want the development database seeded when it is empty, so that I can try the application at once.
72. As a developer, I want database migrations applied automatically when the AppHost starts, so that the schema is always current.
73. As a developer, I want automated tests of the rules and of the server against a real PostgreSQL database, so that I can change the code with confidence.

## Implementation Decisions

### Application shape

- A .NET Aspire 17 AppHost starts PostgreSQL and one ASP.NET Core server. The server serves both the Blazor WebAssembly app and its HTTP API on `http://localhost:5080`.
- Modules:
  - **AppHost**: orchestration.
  - **Server**: sign-in, authorisation, board operations, persistence, migrations and seeding.
  - **Web client**: the screens, built with Fluent UI Blazor.
  - **Board rules**: pure logic with no UI or database, used by both client and server.
  - **Contracts**: the request and response shapes shared by client and server.
- Database data survives restarts of the AppHost. This needs a data volume and a database password that stays the same between runs.
- The start command must work on a clean machine with only the .NET 10 SDK and Docker. The default launch profile selects `Development` and must not depend on a trusted development certificate.
- Migrations run automatically at startup. Seeding follows, only in `Development` and only when the database is empty.

### Sign-in and security

- ASP.NET Core Identity, with email and password stored in the application's own database. No external sign-in and no separate identity server.
- Cookie sign-in on the same origin. No tokens are held by browser code (see the decision record).
- The cookie is HttpOnly and SameSite=Strict, and is marked Secure when served over HTTPS. `TASK.md` requires plain HTTP on localhost.
- The session cookie ends when the browser closes. A session expires after 30 minutes without activity and at most 8 hours after sign-in. There is no "remember me".
- Sessions are recorded on the server, so signing out makes a copied cookie useless.
- Every state-changing request, including sign-in and sign-out, needs an anti-forgery token.
- Five failed sign-ins lock the user for five minutes. The failure message is the same for an unknown email, a wrong password and a locked user.
- Responses carry security headers, including a Content-Security-Policy as strict as Blazor WebAssembly and Fluent UI allow.
- Everything requires a signed-in user except the sign-in page, what that page needs to load, and the sign-in request. No health or diagnostic endpoint is anonymous.
- The server checks membership on every board request. Hiding a control in the client is never the only protection.

### Data

- **User**: email, password hash and display name. Avatars show initials, in a colour that stays the same for each user.
- **Board**: name, owner and a deleted marker. The owner is also a member.
- **Membership**: links a board and a user.
- **List**: board, name, position and a removed marker.
- **Card**: list, title, description, optional date-only due date, position, archived marker and version.
- **Label**: board, name (unique on the board, ignoring case) and one of the five reference colours. The colour is set at creation.
- **Card labels** keep the order in which they were added. **Card assignees** must be members of the board.
- **Checklist item**: card, text, ticked, position and a removed marker.
- Boards, lists, cards and checklist items are never physically deleted. Memberships, assignments and labels on cards are links, and are simply removed.
- Names and titles of boards, lists, cards, labels and checklist items cannot be empty. Only label names must be unique.

### API behaviour

- Operations: sign in, sign out and current user; list, create, open and delete boards; add, rename, move and remove lists; add, open, save, move, archive and restore cards, and list archived cards; create and rename labels; list, add and remove members.
- Outcomes are distinct: not signed in; not found (also used for a board you are not a member of and for a deleted board, so their existence is not revealed); not allowed (a member attempting an owner's action); invalid input; and conflict.
- Only the owner can add and remove members and delete the board. The owner cannot be removed, ownership cannot be transferred and members cannot leave on their own.
- A removed member is unassigned from all cards on the board, including archived ones.
- A list can be removed only when it has no cards apart from archived ones.
- A restored card goes to the end of its former list, or to the end of the first list if the former one has been removed. With no lists, restoring is unavailable and the screen says why.

### Ordering and moving

- New cards go to the bottom of their list. New lists go on the right.
- A move names the card, the list the mover saw it in, the target list and the card to place it before (none means the end). If that other card is no longer in the target list, the card goes to the end.
- A card moved with the dialog's **List** field goes to the bottom of the target list. If the field is unchanged, the card keeps its position.
- Changes to order are applied one at a time per board, so simultaneous moves cannot corrupt the order.
- With a filter on, a card dropped on a visible card lands just before it, and one dropped at the end of a list goes to the end of the whole list. Hidden cards keep their order.

### Conflicts

- The dialog's **Save** sends every field and checklist change in one request with the version that was opened. It is applied completely or not at all.
- The version changes when a card's content, assignees, labels, checklist, list or archived state changes. Reordering within a list, renaming a list and renaming a label do not change it.
- **Save** and **Remove card** with an old version are refused. The dialog stays open with the user's text and offers **Reload**. If the card has been archived, reloading says so and closes the dialog.
- A drag is refused only if the card has been moved to another list or archived, or the target list has been removed. The board then reloads.
- For list names, label names and list order, the last change wins.
- There are no live updates. Others' changes appear after a reload.

### Screens

- **Sign-in**, **board overview**, **members** and **archived cards** are not in the reference. They follow its style.
- **Overview**: one tile per board, ordered by name, and a form for a new board.
- **Board**: header with board name, member avatars, **Members**, **Archived cards**, label filters in alphabetical order and the text filter. The owner also has a way to delete the board.
- **List menu**: *Rename*, *Move left*, *Move right*, *Remove*.
- **Card on the board**: labels, title, due date as day and month (for example "30 Dec", plus "overdue" when it applies), checklist progress as "3 of 5" (nothing when there are no items; distinct when complete) and assignee avatars.
- **Card dialog**: as in the reference. **Remove card** asks for no confirmation, because the card can be restored. It archives the card as last saved, discarding unsaved edits.
- Creating or renaming a label takes effect at once, even if the card dialog is then cancelled. Adding the label to the card waits for **Save**.
- A card is overdue from the day after its due date, judged by the viewer's local date, whichever list it is in.
- The filter ignores case, is not saved and survives neither reload nor leaving the board. List counts show the cards currently visible.
- While dragging, a placeholder shows where the card will land, as in the annotated reference.
- Cards, menus and dialogs can be reached and operated with the keyboard. A selected filter is shown by more than colour, and the colours offered for labels have names.
- Use a Fluent UI component for every interactive element the library has one for, and record any deviation and its reason.
- Include every `data-testid`, `data-list-name` and `data-card-title` attribute in the verification contract.

### Seed data

- As in `TASK.md`. Due dates are relative to the day of seeding.
- The five labels take their colours from the reference.
- *Design the pricing page* has the description and checklist items shown in the card screenshot. Other checklist item texts are made up, matching the counts.

## Testing Decisions

A good test checks behaviour that a user or caller can observe, through a public interface. It does not depend on internal structure, table layout or private methods, so it survives refactoring.

There are two seams, agreed with the product owner. The repository has no code yet, so there is no prior art.

1. **The server's HTTP API with a real PostgreSQL database** (the main seam). Integration tests start the application through the AppHost, sign in as the seeded users and call the API. They cover:
   - migrations and seeding on an empty database;
   - sign-in, sign-out, lockout, anti-forgery and anonymous access being refused;
   - membership and owner-only actions;
   - adding and moving lists and cards, and list removal;
   - archiving, restoring and board deletion;
   - conflicting saves, removals and drags.

   They use a throwaway database, never the developer's data, and need Docker.
2. **The board rules**, with unit tests: overdue, filter matching, where a moved card lands (including with a filter on), where a restored card goes, checklist progress and name validation.

There are no browser tests; the product owner has their own check. The screens, including drag and drop, are checked by hand in Chrome against the screenshots.

## Out of Scope

- Self-registration, password reset and sending email.
- External sign-in and a separate identity server.
- Live updates.
- Permanent deletion, and restoring a deleted board in the application.
- Renaming boards, transferring ownership and leaving a board.
- Removing labels from a board, and custom colours.
- More than one checklist per card, reordering checklist items, and assignees or dates on items.
- Reminders, comments, attachments, activity history and notifications.
- Saved filters.
- Dragging lists, touch dragging and phone layouts.
- Reordering cards within a list without a mouse (see below).
- Browser tests.

## Further Notes

- **Accepted gap against `TASK.md`:** feature 3 says the same move is possible without a mouse. The product owner decided that the dialog's **List** field is enough. A card can therefore be moved between lists without a mouse, but not reordered within one. The final delivery message must say this.
- The final delivery message must also list any deviation from Fluent UI components, as `TASK.md` requires.
- Fluent UI Blazor 5.1 and Aspire 17 are recent, and version 5 of Fluent UI differs a lot from version 4. Check the documentation for these versions instead of relying on older examples.
- Outside `Development` nothing creates users, so nobody can sign in. This follows from leaving out self-registration.
