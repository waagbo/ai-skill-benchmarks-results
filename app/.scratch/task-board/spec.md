# Spec: Task board

Status: ready-for-agent

`TASK.md` is the source of truth for the technology, the features, the seed data and the verification contract. The screenshots in `reference/` show the intended design. This spec adds the decisions made with the product owner. `GLOSSARY.md` defines the terms used here.

## Problem Statement

A small team needs to see what work there is, how far along it is and who is doing it. Without a shared place for this, members cannot tell what is in progress, what is late or what is theirs, and changes one person makes can be lost or overwritten by another.

## Solution

A web application in the style of Trello. A User signs in and sees their Boards. A Board holds Lists of Cards that Members move as the work progresses. A Card carries a title, description, Labels, Due date, Checklist and Assignees, and shows the important ones on the Board. Members can filter Cards by text and Label. All changes are stored on the server and survive a reload and a restart.

## User Stories

### Sign-in and boards

1. As a User, I want to sign in with email and password, so that only I can use my access.
2. As a User, I want a clear message when sign-in fails, so that I can try again.
3. As a User, I want to sign out, so that nobody else can use my session on a shared computer.
4. As a visitor, I want every page but the sign-in page to require signing in, so that the team's work stays private.
5. As a User, I want to see the Boards I am a Member of after signing in, so that I can open one.
6. As a User, I want to create a Board, so that my team can organise a new piece of work, with me as its Owner.
7. As a new Owner, I want the Board to start with no Lists and with the Labels Content, Design, Development, Marketing and Research, so that I can set it up my way.

### Members

8. As a Member, I want to see who the Members of a Board are, so that I know who is on the team.
9. As an Owner, I want to add an existing User as a Member by typing their email address, so that they can work on the Board.
10. As an Owner, I want to be told when no User has that email address, so that I can correct it.
11. As an Owner, I want to remove a Member, so that they can no longer see or change the Board.
12. As an Owner, I want a removed Member to be unassigned from the Board's Cards, so that Assignees are always Members.
13. As an Owner, I want to delete a Board after confirming, so that it disappears for everyone.
14. As a Member, I want only the Owner to be able to manage Members and delete the Board, so that the team cannot be changed by accident.
15. As a User who is not a Member, I want no access to a Board, even by its address, so that boards are private.

### Lists

16. As a Member, I want to see the Lists in a fixed order with their card counts, so that I can read the Board at a glance.
17. As a Member, I want to add a List, so that the Board matches how we work.
18. As a Member, I want to rename a List, so that its name stays accurate.
19. As a Member, I want to move a List left or right from its menu, so that the order reflects our process.
20. As a Member, I want to remove a List that has no Cards, so that unused Lists do not clutter the Board.
21. As a Member, I want removal of a List with Cards to be refused with a reason, so that no work disappears.

### Cards

22. As a Member, I want to add a Card with a title to any List, so that I can record work.
23. As a Member, I want to open a Card and see all its fields, so that I understand the work.
24. As a Member, I want to edit the title and description, so that the Card stays accurate.
25. As a Member, I want to set, change and clear the Due date, so that the team knows when work is due.
26. As a Member, I want to add and remove the Board's Labels on a Card, so that it is categorised.
27. As a Member, I want to assign several Members to a Card and unassign them, so that responsibility is clear.
28. As a Member, I want to add, rename, tick and remove Checklist items, so that I can break the work into steps.
29. As a Member, I want my edits in the card dialog applied together when I press Save, so that half-finished edits are not stored.
30. As a Member, I want Cancel to discard my edits, so that I can look without changing anything.
31. As a Member, I want to drag a Card within its List, so that I can set priority.
32. As a Member, I want to drag a Card to a position in another List, so that the Board shows progress.
33. As a Member, I want to see where a dragged Card will land, so that I drop it in the right place.
34. As a Member who does not use a mouse, I want to move a Card to another List with the List field in the card dialog, so that I can update progress.

### Archived Cards

35. As a Member, I want removing a Card to archive it, so that nothing is lost by mistake.
36. As a Member, I want to see the Board's Archived Cards, so that I can find removed work.
37. As a Member, I want to restore an Archived Card to the bottom of its old List, so that work can resume.
38. As a Member, I want to choose a List when the old one has been removed, so that the Card can still be restored.

### Labels, progress and filtering

39. As a Member, I want to add a Label with a name and one of the design's colours, so that the Board has the categories we need.
40. As a Member, I want to rename a Label, so that it stays meaningful on every Card that has it.
41. As a Member, I want every Label to show its name as well as its colour, so that I can tell them apart without colour.
42. As a Member, I want Cards to show their Due date, so that I see what is coming up.
43. As a Member, I want Overdue Cards to be marked with the word "overdue" as well as a colour, so that they stand out.
44. As a Member, I want Cards to show Checklist progress, with a finished Checklist marked, so that I see how far the work is.
45. As a Member, I want Cards to show the initials of their Assignees, so that I see who is working on what.
46. As a Member, I want to filter Cards by text in their title or description, so that I can find one quickly.
47. As a Member, I want to select one or more Labels and see Cards with any of them, so that I can focus on certain kinds of work.
48. As a Member, I want text and Label filters to apply together, so that I can narrow the result further.

### Concurrent changes and persistence

49. As a Member, I want my Save refused when someone else has edited, moved or archived the Card since I opened it, so that their change is not overwritten.
50. As a Member whose Save was refused, I want my text to stay on screen until I choose to reload, so that I can copy what I wrote.
51. As a Member, I want a drag refused, and the Board refreshed with a message, when the Card has since been moved or archived, so that I do not undo someone else's move.
52. As a Member, I want my changes to be there after a reload and a restart, so that I can trust the Board.

## Implementation Decisions

### Shape

- C# on .NET 10, Blazor WebAssembly with Fluent UI Blazor 5.1, PostgreSQL with migrations, and .NET Aspire 17, as `TASK.md` requires. The AppHost project is `src/TaskBoard.AppHost`.
- One ASP.NET Core host serves both the Blazor WebAssembly client and its own JSON API from the same address, `http://localhost:5080`.
- Domain rules (ordering, Overdue, filtering, conflict checks) live in code shared by client and server that has no UI or database dependency.
- The server enforces every rule. Client checks exist only for usability.

### Sign-in and authorisation

- ASP.NET Core Identity stores Users in the application's database. There is no external provider or separate identity server.
- The session is an `HttpOnly`, `SameSite=Strict` cookie. No token is readable by browser code. The cookie is `Secure` whenever the request is HTTPS; the contract address is plain HTTP on localhost.
- State-changing requests are protected against cross-site request forgery.
- Repeated failed sign-ins lock the User out for a short time, and the failure message does not reveal whether the email exists.
- The API requires a signed-in User by default and answers 401 rather than redirecting. The client sends signed-out visitors to the sign-in page. The sign-in request and the static files needed to show that page are the only anonymous access.
- A Board and everything on it is reachable only by its Members. Others get the same answer as for a Board that does not exist.

### Data

- A Board has Members (one of them the Owner), Lists and Labels. A List holds ordered Cards. A Card has at most one Checklist, any number of the Board's Labels, and any number of Assignees who are Members.
- Nothing is deleted permanently: removed Cards, Lists and Boards are marked and hidden. The one exception is a Checklist item, which is gone once the Save that removes it succeeds. Removing an assignment, a Label from a Card or a membership just ends that link.
- A List can be removed when it has no Cards other than Archived Cards.
- A Due date is a calendar date without time. A Card is Overdue when that date is before today in the viewer's time zone, whatever its List or Checklist.
- Label names are unique on a Board. A colour can be used by several Labels. Labels cannot be removed or recoloured.
- Ordering is stored so that moving one Card does not change the others.

### Saving and conflicts

- A card dialog Save is one request and succeeds or fails as a whole. It carries the version of the Card that was opened.
- The version changes when the Card is edited, moved, archived, restored or loses an Assignee, including changes to its Checklist, Labels and Assignees. Moving other Cards and renaming a Label do not change it.
- A drag is checked only against moves and archiving of that Card, so another Member's text edit does not block it.
- Changing the List field and saving puts the Card at the bottom of that List.
- Adding or renaming a Label takes effect at once, even if the card dialog is then cancelled.
- Renaming and reordering Lists has no conflict check: the last change wins.
- There are no live updates. Others see changes after a reload.

### Interface

- Follow the screenshots. Where this spec adds what they do not show (List menu actions, Archived Cards, Label renaming, deleting a Board), use the same style.
- Use a Fluent UI component for every interactive element the library has one for. Record any deviation and its reason for the final message.
- Check component names and behaviour against the 5.1 documentation or package, since they differ from earlier major versions.
- The `data-testid`, `data-list-name` and `data-card-title` attributes match `TASK.md` exactly.
- Cards hidden by the filter are not shown, and the filter is not stored.
- Removing a Card asks for no confirmation. Deleting a Board does.

### Running and seeding

- `dotnet run --project src/TaskBoard.AppHost` is the only step: the database starts, migrations are applied and the web application listens on port 5080.
- The database keeps its data in a persistent volume, with a password that stays the same between runs. Sessions also survive a restart.
- In `Development`, an empty database is seeded with the users and Board in `TASK.md`, with Due dates relative to the day of seeding. A database with a deleted Board is not empty.

## Testing Decisions

- A good test checks behaviour that a User or caller can observe: responses, stored state after reading it back, and results of rules. It does not check private methods, call order or table layout.
- **Primary seam: the web host's HTTP API, run against a real PostgreSQL database.** Cover sign-in, access by Members and non-members, Owner-only actions, Card Save and conflicts, moving, archiving and restoring, and List removal. The product owner requires at least one such test.
- **Second seam: the shared domain rules, unit tested.** Cover ordering, Overdue (including the day boundary) and filtering.
- There are no browser tests. The product owner has a separate automated check for the finished application.
- There is no prior art: the repository has no code yet.

## Out of Scope

- Self-registration, password reset, email sending, external sign-in.
- Live updates and reminders.
- Permanent deletion, and restoring a deleted Board or a removed List.
- Renaming a Board, handing over ownership, the Owner leaving, Members removing themselves.
- Removing or recolouring Labels, and custom colours.
- More than one Checklist per Card; Assignees or dates on Checklist items.
- Dragging Lists.
- Reordering a Card within its List without a mouse.

## Further Notes

- `TASK.md` asks that "the same move" be possible without a mouse, including within a List. The product owner decided that the List field is enough, so this is a known difference to state in the final message.
- The product owner was shown these points as filled in by the agent, and moved on without changing them: a List with only Archived Cards counts as empty; restore placement; what Save covers; Label uniqueness and no removal or recolouring; confirmation only for deleting a Board; effects of removing a Member; no Board renaming; viewer's time zone.
- Chosen by the agent while writing this spec: the sign-in lockout and the card count in a List header following the filter.
