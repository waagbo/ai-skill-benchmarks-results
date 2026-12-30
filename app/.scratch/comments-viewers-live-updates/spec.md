# Spec: Comments, viewers and live updates

Status: resolved

This spec builds on `FOLLOW-UP.md`, on `TASK.md` and on the earlier spec in `.scratch/task-board/spec.md`. The **verification contract** and the **seed data** in `TASK.md` and `FOLLOW-UP.md` are binding and are not repeated here. Where this spec differs from the earlier one, this spec is the later decision: live updates were out of scope there, and what it allows any Member to change is now for the Owner and Editors only. Terms are defined in `GLOSSARY.md`. See also the ADRs in `docs/adr/`.

## Problem Statement

The task board is in use, and teams are missing three things. Talk about a Card happens somewhere else, so the reasons behind it are lost. People who only need to follow the work must be given the right to change it, or be left out. And the Board on screen goes stale while others work, so people act on old information and have their saves refused.

## Solution

Cards get Comments, shown with their author and time, and each Card shows how many it has. A Board's Owner makes each Member an Editor or a Viewer; a Viewer sees the whole Board and can change nothing. An open Board follows the changes others make within 5 seconds, without a reload, and never throws away what someone is typing while they can still see the Board. Boards already in the database are upgraded and kept.

## User Stories

### Roles

1. As an Owner, I want to choose Editor or Viewer when I add a Member, so that people get only the rights they need.
2. As an Owner, I want Editor to be the preselected role, so that the common case takes no extra step.
3. As an Owner, I want to change a Member's role later, so that rights follow what people do.
4. As an Owner, I want to remain the Owner, so that a Board always has someone who manages it.
5. As a Member, I want to see each Member's role, so that I know who can change the Board.
6. As an Editor, I want to do everything on the Board except manage Members and delete it, so that my daily work is not blocked.
7. As an Owner, I want a role change to apply at once, even to someone who has the Board open, so that a new Viewer can change nothing more.
8. As an Owner, I want a Member made a Viewer to be unassigned from every Card, Archived cards included, so that only people who can do the work are Assignees.
9. As an Editor, I want Viewers to be left out when I assign a Card, so that I cannot make a follower responsible for it.
10. As an Owner, I want a removed Member to be taken off the Board at once and to receive no more updates, so that our work stays private.

### Viewers

11. As a Viewer, I want to find the Board on my overview, so that I can follow it.
12. As a Viewer, I want to see all Lists and Cards with their Labels, Due dates, progress, Assignees and number of Comments, so that I know where the work stands.
13. As a Viewer, I want to open a Card and read its title, description, List, Due date, Labels, Checklist, Assignees and Comments, so that I understand the work.
14. As a Viewer, I want to see no control that changes the Board, so that I am never offered something I will be refused.
15. As a Viewer, I want to filter Cards by text and by Label, so that I can find what I follow.
16. As a Viewer, I want to see who the Members are, so that I know whom to ask.
17. As a Viewer, I want to see the Archived cards, so that I see the whole Board.
18. As an Owner, I want the server to refuse every change from a Viewer, so that hiding controls is not the only protection.

### Comments

19. As an Owner or Editor, I want to write a Comment on a Card, so that discussion stays with the work.
20. As an Owner or Editor, I want a Comment stored as soon as I submit it, so that it does not depend on saving the Card.
21. As an Owner or Editor, I want to write several lines and have the line breaks kept, so that longer remarks stay readable.
22. As a Member, I want Comments shown as plain text, so that what was typed is what I read.
23. As a Member, I want to see each Comment's author and time, so that I know who said what and when.
24. As a Member, I want Comments oldest first with the field for a new one below, so that they read as a conversation.
25. As a Member, I want a Card to show its number of Comments when it has any, so that I can see where there is discussion.
26. As an Owner or Editor, I want to delete my own Comment, so that I can take back a mistake.
27. As an Owner, I want to delete any Comment on my Board, so that I can clear out what does not belong there.
28. As someone deleting a Comment, I want to be asked to confirm, so that one stray click does not remove it from view.
29. As a team, we want a Deleted comment to be kept, so that nothing is lost permanently.
30. As a Member, I want Comments to be impossible to edit, so that what was answered stays as it was said.
31. As a Member, I want the Comments of a removed Member to stay with their name, so that the history still makes sense.
32. As an Owner or Editor, I want an empty Comment to be refused, so that no blank entries appear.
33. As an Owner or Editor, I want Save to stop and ask me to post or clear a Comment I have not submitted, so that I neither lose it nor post it by accident.
34. As an Owner or Editor, I want Cancel and Escape to discard an unsubmitted Comment like my other unsaved changes, so that I can still back out.
35. As an Owner or Editor, I want my Comment never to make someone else's Save be refused, so that discussion does not get in the way of the work.

### Live updates

36. As a Member, I want changes others make to my open Board to appear within 5 seconds without reloading, so that I work from the current state.
37. As a Member, I want this for everything on the Board (Lists, Cards, their order, Labels, Members, roles, Comments and Archived cards), so that nothing on screen is quietly out of date.
38. As a Member, I want the open card dialog, Members dialog and Archived cards dialog to follow too, so that what I am reading is current.
39. As a Member, I want my filter to stay as I set it when the Board updates, so that my view is not reset.
40. As a Member, I want to keep my place on the page when the Board updates, so that I am not interrupted.
41. As an Owner or Editor, I want an update to leave a drag alone until I drop the Card, so that the Board does not change under my pointer.
42. As a Member, I want the Board to catch up by itself after the connection drops or the server restarts, so that I do not have to remember to reload.
43. As a Member, I want to be told the Board is not found once I am removed or it is deleted, so that I know it is no longer mine to see.
44. As a User who signs out, I want my other open pages to go to sign-in, so that nobody can keep reading there.
45. As a User who is not a Member, I want to be told nothing about a Board, so that its activity stays private.

### Not losing what is typed

46. As an Owner or Editor with untouched fields in an open card dialog, I want them to update when someone else changes the Card, so that I see the change without doing anything.
47. As an Owner or Editor with unsaved changes in the card dialog, I want them kept and to be told that someone else changed the Card, so that nothing I typed disappears.
48. As that Owner or Editor, I want to load the new version when I choose, so that I can copy my text first.
49. As a Member, I want my own save or Comment never to be reported as someone else's change, so that the warning can be trusted.
50. As an Owner or Editor typing a new Card title, List name, Label name, Comment or Member email, I want it to survive updates, so that other people's work does not erase mine.
51. As an Owner or Editor whose open Card is archived by someone else, I want to be told and to keep what I typed, so that I can use it elsewhere.
52. As an Editor who is made a Viewer while typing, I want my text to stay where I can copy it, with the reason it cannot be saved, so that it is not thrown away.
53. As an Owner or Editor adding a Card to a List that someone else removes, I want my text to stay where I can copy it, with the reason, so that it is not thrown away.

### Existing data and running the application

54. As a team already using the board, we want the new version to upgrade our database and keep everything in it, so that no work is lost.
55. As an existing Member, I want to be an Editor after the upgrade, so that I can carry on as before.
56. As a developer, I want an empty database to be seeded with Dave as a Viewer and two Comments, so that the new features can be tried at once.
57. As a developer with an existing development database, I want Dave added if there is no Dave User, so that I can try the Viewer role without losing my data.
58. As an Owner of a seeded Board who has removed Dave, I want him to stay removed after a restart, so that start-up does not undo my decision.

## Implementation Decisions

### Roles and access

- There are three roles: Owner, Editor and Viewer. The role stored today as Member becomes Editor. A Board still has exactly one Owner, whose role cannot change.
- The rules library says what each role may do: see the Board (all); change it, comment and be an Assignee (Owner and Editor); manage Members and delete the Board (Owner); delete a given Comment (the Owner any, an Editor their own, a Viewer none). The server and the browser app both use these rules.
- The server enforces them. A Viewer's request to change anything on a Board is refused as forbidden. This is checked in one place for all Board requests, so that a new request is covered without anyone remembering to. A non-Member still gets the same answer as for a Board that does not exist.
- Making an Editor a Viewer unassigns them from every Card on the Board, Archived cards included, in the same transaction as the role change and under the same Board lock as removing a Member. Each Card affected gets a new version. A save that would newly assign a Viewer is refused.

### Data and upgrade

- A membership holds one of the three roles.
- A new entity, Comment: its Card, its author, its text (at most 5,000 characters), when it was written and, if deleted, when. The author is a User rather than a membership, so a Comment outlives the Member's removal. A Deleted comment is kept (ADR-0001).
- Times are stored as points in time and shown in the reader's local time, like "28 Dec, 14:05".
- The schema changes through new migrations only, and the existing ones are left as they are. The upgrade turns every stored Member role into Editor, adds the storage for Comments and keeps all other data. It runs when the server starts, as today.

### Seed data

- An empty database in `Development` also gets Dave as a Viewer of *Website relaunch*, and the two Comments from `FOLLOW-UP.md` with distinct times so that Bob's comes first.
- A `Development` database that already has data gets only Dave, and only if there is no Dave User. He is added as a Viewer to every Board called *Website relaunch* that Alice owns and that is not deleted. If there is none, he is created with no Board.
- Once Dave exists, start-up changes nothing for him. Outside `Development` nothing is seeded.

### API contract

- **Members:** adding one now takes a role, Editor or Viewer. A new operation changes a Member's role. Both are for the Owner only, and neither can make an Owner or change the Owner's role.
- **Comments:** read a Card's Comments (any Member), add one, delete one. They sit under the Board's requests, so the same access rules apply.
- Reading a Board gives each Card's number of Comments, not counting Deleted ones, but not the Comments themselves.
- A Comment's surrounding white space is dropped. An empty or over-long one is refused, as is one on a Card that is no longer on the Board.
- Adding or deleting a Comment does not change the Card's version.

### Live updates

- Use SignalR, which comes with ASP.NET Core; the browser app needs its client package. The connection requires sign-in, carries messages from the server only, and so changes nothing (ADR-0002).
- After any successful request that changes a Board, the server tells every current Member, and anyone who has just stopped being one, that the Board changed. The message holds only the Board's id. It is sent from one place for all Board requests.
- The browser app then reads the Board again through the API. Access rules are therefore applied by the API alone: a removed Member finds no Board, and a new Viewer learns their role.
- Who to tell is worked out from the current Members when the message is sent. There are no subscriptions to keep up to date, and a removed Member hears nothing after the message that takes them away.
- Messages that arrive during a read lead to one more read, not one each. A message that arrives during a drag is acted on when the drag ends.
- The browser app keeps reconnecting at short intervals for as long as it is open, and reads the Board again once reconnected.
- Signing out tells the User's other open pages to check again, which sends those that have lost their session to sign-in.

### The card dialog while the Board changes

A rule in the rules library decides this from the Card as the dialog has it, what the User has changed, the Card as it is now (or that it is gone) and the User's role.

| Situation | What the dialog does |
| --- | --- |
| Card unchanged | Leaves the fields alone. Comments and the names of Labels, Lists and Members still update |
| Card changed, nothing typed | Takes the new version |
| Card changed, something typed | Keeps what was typed, says that someone else changed the Card, and offers to load the new version. Saving stays refused until then |
| Card archived | Keeps what was typed, says the Card is no longer on the Board, and offers no save |
| User now a Viewer, nothing typed | Becomes the Viewer's dialog |
| User now a Viewer, something typed | Keeps the text to be read and copied, says why it cannot be saved, and offers no save |
| User can no longer see the Board | Closes, and the page says the Board is not found |

- The User's own save, removal or Comment is never reported as someone else's change, even when the update arrives before the answer to their request.
- Updating the dialog or loading a new version never clears the comment field or a Label name being typed.

### What is typed elsewhere

- While the User can still see the Board, an update never clears or closes the field for a new Card, a new List, a List's new name or a Member's email.
- If such text can no longer be saved, because the User is now a Viewer or the List is gone, it stays where it can be read and copied, with the reason and no way to save it. Once the User closes it, it is gone.
- A User who can no longer see the Board, or who is signed out, is taken away at once, and what they typed is lost.

### Interface

- Comments are in the card dialog, oldest first, followed by a multi-line field and a submit button. Enter starts a new line. Each Comment shows its author, time and text.
- A Comment the User may delete has a delete control, which asks for confirmation.
- A Card shows its number of Comments only when it has any.
- The Members dialog shows each Member's role. The Owner chooses it when adding and can change it on each Member's row.
- A Viewer has no way to add, rename, move or remove a List, to add or drag a Card, to manage Members or to restore a Card.
- A Viewer's card dialog shows everything as plain text with only a Close button. It has none of `card-dialog-title`, `card-dialog-description`, `card-dialog-list`, `card-dialog-save`, `card-dialog-remove`, `comment-input` or `comment-submit`.
- Use a Fluent UI component for every interactive element the library has one for, as before.

## Testing Decisions

A good test exercises behaviour that a User or caller can observe, through a public interface, and does not depend on how the code is arranged inside.

The product owner agreed to two seams, both already in use, and no new one. They require unit tests for the rules and at least one integration test against a real PostgreSQL database.

1. **The server from outside, against a real PostgreSQL database** (the main seam): the HTTP API, and the live-update connection as the browser app uses it.
   - Every change is refused to a Viewer, and the Owner's operations to an Editor.
   - Role changes, including unassigning from Cards and Archived cards.
   - Adding, reading, counting and deleting Comments, who may delete which, and that the Card's version stays.
   - Live updates: with two Users connected, each kind of change by one reaches the other within 5 seconds. A non-Member hears nothing, a removed Member hears of the removal and nothing after, a refused request tells nobody, and a signed-out connection is refused.
   - Upgrade: a database is brought to the last migration of today, filled as today's version would fill it, and opened by the new server. Everything is still there, Members are Editors and Dave is there.
   - Seeding an empty database and one with data, including that a removed Dave stays removed.
2. **The public functions of the rules**, with unit tests and no database: what each role may do, including deleting Comments and being assigned, and every row of the card dialog table.

Prior art: the existing integration tests run the server against a disposable PostgreSQL container with signed-in clients that behave like the browser app, and each existing rule has its own unit tests.

No browser tests: the product owner has their own check. The screens are still to be tried in a real browser while building, with two Users side by side, including what a Viewer sees, typed text surviving updates and the new `data-testid` attributes.

## Out of Scope

- Editing Comments, and seeing or restoring Deleted comments.
- Replies, mentions, reactions, attachments and formatting in Comments.
- Notifications about Comments or changes, by email or in the app.
- Live updates on the board overview.
- Showing who else has a Board open, or who made a change.
- Merging two people's changes to the same Card.
- Transferring ownership, and Members leaving a Board on their own.
- Working offline, and showing that the connection is lost.
- Running more than one server at once.
- Browser tests.

## Further Notes

- `TASK.md` asks that any place where a Fluent UI component is not used, although the library has one, is reported with the reason in the final message.
- Live updates as described assume one server. More than one would need SignalR to share messages between them.
- The Viewer's card dialog is our reading of "Viewers only read". The product owner was shown it and did not correct it.

### Defaults chosen while writing this spec

These were not discussed. Change any that are wrong.

- Comments go in the card dialog's main column, below the Checklist.
- Enter in the comment field starts a new line rather than posting.
- A Comment's surrounding white space is dropped.
- An update that arrives during a drag waits until the Card is dropped.
- A card dialog whose Card is archived by someone else stays open with the message, even if nothing was typed.
- Text kept because it can no longer be saved is gone once the User closes it.
- Loading a new version keeps what is in the comment field and the Label name fields.
