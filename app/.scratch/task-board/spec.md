# Spec: Task board

Status: ready-for-agent

`TASK.md` is the source for the technology requirements, the verification contract (start command, address, `data-testid` attributes) and the seed data. The screenshots in `reference/` show the intended design. This spec adds the product owner's decisions. Where the two differ, this spec says so.

## Problem Statement

A small team needs one place to see what work there is, who is doing it, when it is due and how far it has come, and to change that as the work progresses.

## Solution

A web application in the style of Trello. A signed-in User sees their Boards. A Board holds Lists of Cards that Members drag as work progresses. Cards carry a description, Labels, a Due date, a Checklist and Assignees. All changes are stored on the server.

## User Stories

### Sign-in and overview

1. As a User, I want to sign in with email and password, so that only I can use my access.
2. As a User, I want a clear message when sign-in fails, so that I can try again.
3. As a User, I want to sign out, so that others using my computer cannot see my Boards.
4. As a User, I want to stay signed in across a page reload, so that I am not interrupted.
5. As a visitor, I see nothing but the sign-in page until I sign in.
6. As a User, I want an overview of the Boards I am a Member of, so that I can open one.
7. As a User, I want to create a Board and become its Owner, so that my team can start working.

### Board and Lists

8. As a Member, I want to see a Board's name, Members and Lists with their card counts, so that I get an overview.
9. As a Member, I want to add a List, so that the Board matches how we work.
10. As a Member, I want to rename a List, so that its name stays accurate.
11. As a Member, I want to move a List left or right, so that the order reflects our process.
12. As a Member, I want to remove a List that has no Cards, so that the Board stays tidy.
13. As a Member, I want to be told why a List with Cards cannot be removed, so that I know what to do.

### Cards

14. As a Member, I want to add a Card with a title to any List, so that work is captured quickly.
15. As a Member, I want to open a Card and see all its fields, so that I understand the work.
16. As a Member, I want to edit a Card's title and description, so that it stays correct.
17. As a Member, I want to drag a Card within a List, so that I can order work.
18. As a Member, I want to drag a Card to another List, so that progress is visible.
19. As a Member who does not use a mouse, I want to move a Card to another List from the dialog.
20. As a Member, I want to set, change and clear a Due date, so that the team knows when work is wanted.
21. As a Member, I want to see the Due date on the Card, so that I need not open it.
22. As a Member, I want Overdue Cards to stand out by text as well as colour, so that I notice them.
23. As a Member, I want to add, tick, rename and remove Checklist items, so that I can track the steps.
24. As a Member, I want to see Checklist progress on the Card and in the dialog, with a completed Checklist marked.
25. As a Member, I want to assign and unassign Members, so that responsibility is clear.
26. As a Member, I want to see Assignees on the Card, so that I know whom to ask.
27. As a Member, I want to save my edits together or cancel them all, so that I control what changes.
28. As a Member, I want my Save refused if someone else changed the Card, so that I do not overwrite their work.
29. As a Member whose Save was refused, I want to be told and to reload when I choose, so that I can copy my text first.

### Labels and filter

30. As a Member, I want to put Labels on a Card and take them off, so that work is categorised.
31. As a Member, I want to add a Label with a name and one of the preset colours, so that the Board has our categories.
32. As a Member, I want to rename a Label, so that every Card using it shows the new name.
33. As a Member, I want Labels to show their names as well as colours, so that I can tell them apart without colour.
34. As a Member, I want to filter Cards by text in title and description, so that I find work quickly.
35. As a Member, I want to filter by one or more Labels, so that I see one kind of work.
36. As a Member, I want to clear the filter and see every Card again.

### Archive

37. As a Member, I want removing a Card to archive it, so that nothing is lost.
38. As a Member, I want to see a Board's Archived cards, so that I can find removed work.
39. As a Member, I want to restore an Archived card, so that a removal can be undone.
40. As a Member restoring a Card whose List is gone, I want to choose a List for it.

### Members and ownership

41. As an Owner, I want to add a Member by the email address of an existing User, so that they can work on the Board.
42. As an Owner, I want to be told when no User has that email address.
43. As an Owner, I want to remove a Member, so that they can no longer see the Board.
44. As a Member, I want to see who the Members are.
45. As an Owner, I want to delete a Board after confirming, so that finished work no longer clutters the overview.
46. As a User who is not a Member, I cannot see or change a Board by any route.
47. As a team member, I want changes to survive reloads and restarts.

## Implementation Decisions

### Shape

- C# on .NET 10. Blazor WebAssembly client with Fluent UI Blazor 5.1, an ASP.NET Core API, PostgreSQL with EF Core migrations, and Aspire 17. The AppHost project is `TaskBoard.AppHost`.
- One ASP.NET Core server serves the client and the API from `http://localhost:5080` (ADR-0001).
- A rules module holds the business rules with no dependency on web or database: access by role, ordering and moving, List removal, stale-Save detection, Overdue, filtering and Label name uniqueness. The API and, where useful, the client call it.
- Client and server share the request and response contracts.
- Use a Fluent UI component for every interactive element the library covers. Any deviation is reported with its reason.

### Data

- Entities: User, Board, Membership (role Owner or member), List (position), Card (List, position, title, description, Due date as a date without time, archived, version), Label (Board, name, colour), Card label, Checklist item, Card assignee.
- Nothing is deleted permanently (ADR-0002). Cards are archived, and deleted Boards and removed Lists are kept but hidden. Checklist item removal and taking a Label, Assignee or Member off are ordinary edits.
- Label names are unique within a Board. Labels cannot be deleted. The colours are the five in the design (purple, amber, blue, pink, teal).
- A new Board has no Lists and the Labels Content, Design, Development, Marketing and Research in those colours.
- Exactly one Owner per Board, who cannot be removed or changed. Removing a Member unassigns them from the Board's Cards. Boards cannot be renamed.

### API and security

- Endpoints cover: sign-in, sign-out and current User; list, create, open and delete Boards; add, rename, reorder and remove Lists; create, read, save, move, archive and restore Cards; list Archived cards; add and rename Labels; list, add and remove Members.
- Every endpoint except sign-in requires a signed-in User. Access is checked on the server. A non-Member gets the same "not found" answer as for a Board that does not exist.
- ASP.NET Core Identity with an HttpOnly, same-site cookie, anti-forgery protection on all state-changing requests, and lockout after repeated failed sign-ins. The application must work over plain HTTP on localhost.
- Saving a Card is one request carrying all dialog fields and the version read. It is refused if the Card has since been edited, moved to another List or archived. Reordering within a List and renaming a Label do not count.

### Interaction

- Nothing on a Card is stored until Save. Creating or renaming a Label is a Board change and is stored at once; putting it on the Card waits for Save.
- "Remove card" archives at once, without confirmation, and discards unsaved edits.
- A Card moved by the dialog's List field goes to the bottom of the new List. A restored Card goes to the bottom of its old List. Archived cards do not stop a List from being removed.
- List actions (rename, move left, move right, remove) are in the List's "…" menu.
- The Archived cards view is reached from the Board.
- Deleting a Board asks for confirmation.
- The filter is client-side and not saved. A Card matches if it matches the text (ignoring case) and has any selected Label. With no Labels selected, Labels do not restrict.
- While filtering, List counts show visible Cards, and a dropped Card is placed relative to the visible Card it is dropped on.
- A Card is Overdue from the day after its Due date, by the viewer's local date, whatever its List or Checklist.
- Others' changes appear after a reload.
- Desktop first, working down to 1024 px wide, on current Chrome, Edge and Firefox.

### Running

- `dotnet run --project src/TaskBoard.AppHost` is the only step on a machine with the .NET 10 SDK and Docker. Migrations are applied at startup.
- Database data and the database password persist across restarts.
- In `Development`, an empty database is seeded with the Users, Board, Lists and Cards in `TASK.md`, with Due dates relative to the day of seeding.

## Testing Decisions

- A good test checks behaviour through a public interface, so that internals can change without rewriting it.
- **Unit tests** cover the rules module.
- **Integration tests** (at least one is required) run against a real PostgreSQL database, through the HTTP API. They should cover migrations and persistence, refusal of non-Members, Owner-only actions and a refused stale Save.
- **No browser tests.** The product owner has a separate check for the user interface.
- There is no prior art; the repository has no code yet.

## Out of Scope

- Self-registration, password reset, email sending, external sign-in or a separate identity server.
- Live updates.
- Reminders and due times.
- Assignees or dates on Checklist items; more than one Checklist per Card.
- Custom Label colours; deleting Labels.
- Renaming Boards, transferring ownership, and a screen for restoring deleted Boards.
- Permanent deletion of Cards or Boards.
- Touch and phone layouts.

## Further Notes

- **Accepted deviation from `TASK.md` feature 3:** without a mouse, a Card can be moved between Lists but not reordered within one. The product owner decided the dialog's List field is enough. Report this in the final message.
- Drag and drop and the rest of the user interface are not covered by the tests in this repository.
