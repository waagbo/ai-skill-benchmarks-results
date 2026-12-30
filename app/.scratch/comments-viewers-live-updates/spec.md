# Spec: Comments, viewers and live updates

Status: resolved

This spec builds on `FOLLOW-UP.md` and on the task-board spec (`.scratch/task-board/spec.md`). The **verification contract** and **seed data** in `TASK.md` and `FOLLOW-UP.md` are binding and are not repeated here. Where this spec differs from the task-board spec or those two files, this spec records a later decision by the product owner. Terms are defined in `GLOSSARY.md`. See also the ADRs in `docs/adr/`.

## Problem Statement

The task board is in use, and teams are missing three things. What is said about a piece of work has nowhere to live, so it ends up in messages away from the Card. Some people need to follow a Board, but the only way to let them see it is to let them change it too. And a Board shows other people's changes only after a reload, so people work from an old picture and find out when a save or a drag is refused.

## Solution

Owners and Editors write Comments on Cards, and each Card on the Board shows how many it has. An Owner makes each other Member an Editor or a Viewer; a Viewer sees the whole Board but nothing that changes it. A change to a Board appears within 5 seconds for everyone else who has it open, without a reload and without ever throwing away what someone is typing. Existing databases are upgraded with everything kept.

## User Stories

### Comments

1. As an Owner or Editor, I want to write a Comment on a Card, so that talk about the work stays with it.
2. As an Owner or Editor, I want my Comment stored as soon as I submit it, without saving the Card, so that cancelling the card dialog does not lose it.
3. As an Owner or Editor, I want submitting a Comment to leave my unsaved Card edits as they are, so that I can carry on editing.
4. As an Owner or Editor, I want to save the Card after commenting without being told it has changed, so that my own Comment is not taken for someone else's change.
5. As a Member, I want to see a Card's Comments in the card dialog, oldest first, so that I can follow the conversation in order.
6. As a Member, I want each Comment to show its author and time, in my own time zone, so that I know who said what and when.
7. As a Member, I want the line breaks of a Comment kept, so that it reads as it was written.
8. As a Member, I want Comments shown as plain text, so that nothing typed into one can change the page.
9. As an Owner or Editor, I want to be stopped from submitting a blank Comment or one over 2,000 characters, so that every Comment is readable.
10. As an Owner or Editor whose Comment could not be stored, I want to be told why and keep my text, so that I can try again or copy it.
11. As an Owner or Editor, I want a Comment I typed but did not submit to still be there when I open the Card again, so that closing the dialog does not lose it.
12. As a Member, I want each Card on the Board to show how many Comments it has, so that I can see where there is discussion.
13. As an Owner or Editor, I want to delete my own Comment after confirming, so that I can take back a mistake.
14. As an Owner, I want to delete any Comment on my Board after confirming, so that I can take down what should not be there.
15. As a team, we want a Deleted comment to be kept, so that nothing is lost permanently.
16. As a Member, I want the Comments of someone since removed from the Board to stay, with their name, so that the conversation still makes sense.
17. As a Member, I want a restored Archived card to have its Comments, so that restoring loses nothing.

### Roles

18. As an Owner, I want to choose Editor or Viewer when I add a Member, so that they have the right access from the start.
19. As an Owner, I want Editor to be preselected, so that the usual case takes no extra step.
20. As an Owner, I want to change a Member between Editor and Viewer later, so that their access follows their part in the work.
21. As a Member, I want to see each Member's role, so that I know who can change the Board.
22. As a team, we want the Owner's role to stay as it is, so that a Board always has exactly one Owner.
23. As an Owner, I want a Member who becomes a Viewer to be unassigned from every Card, including Archived cards, so that nobody who only follows is shown as responsible.
24. As an Owner or Editor, I want to assign only the Owner and Editors to a Card, so that every Assignee can do the work.
25. As an Editor, I want to do everything on the Board except manage Members and delete it, so that I am not blocked in daily work.

### Following a Board as a Viewer

26. As a Viewer, I want the Board on my overview, with all its Lists, Cards, Labels, Due dates, Checklist progress, Assignees and Comment counts, so that I can follow the work.
27. As a Viewer, I want to open a Card and read everything on it, including its Comments, so that I understand the work.
28. As a Viewer, I want the card dialog to show plain text and a Close button, so that I am not offered what I cannot do.
29. As a Viewer, I want to see no control that adds, changes, moves, removes or restores anything on the Board, so that it is clear that I only follow it.
30. As a Viewer, I want Cards not to be draggable, so that I cannot seem to move one.
31. As a Viewer, I want to filter Cards, so that I can find what I follow.
32. As a Viewer, I want to see the Members and the Archived cards, so that I see the whole Board.
33. As a team, we want the server to refuse every change from a Viewer, so that hidden controls are not the only protection.
34. As a Viewer of one Board, I want to create Boards of my own, so that my role there does not limit me elsewhere.

### Live updates

35. As a Member, I want others' changes to my open Board to appear within 5 seconds without reloading, so that I work from the current Board.
36. As a Member, I want that for every change to Cards, Lists, Labels, Comments, Members and Archived cards, so that no part of the Board goes stale.
37. As a Member, I want open Members and Archived cards dialogs to update too, so that they agree with the Board.
38. As a Member, I want Comments added or deleted by others to appear in the card dialog I have open, so that I can follow the conversation.
39. As a Member, I want an update to leave my filter, scroll position and keyboard focus where they were, so that I do not lose my place.
40. As an Owner or Editor dragging a Card, I want my Board to wait until I drop it, so that it does not shift under the pointer.
41. As a Member whose connection was lost, I want it to recover by itself and show what I missed, so that I never have to think about it.
42. As a Member, I want changes to simply appear, with no notices and no list of who else is looking, so that the Board stays calm.
43. As an Owner, I want someone I remove to be taken away from the Board at once and get no more updates, so that they no longer see our work.
44. As an Owner, I want someone I make a Viewer to lose the controls at once, so that they can change nothing from then on.
45. As a Viewer made an Editor, I want the controls to appear without reloading, so that I can start working.
46. As a Member of a Board that its Owner deletes while I have it open, I want to be taken away from it, so that I do not work on something that is gone.

### An open Card, and typed text

47. As a Member with a Card open, I want to be told when someone else changes it, so that I know that what I see is old.
48. As a Member with a Card open, I want to load the new version when I choose, so that nothing changes under me.
49. As an Owner or Editor, I want what I typed, ticked and chose to stay until I load the new version, so that nothing is lost.
50. As an Owner or Editor, I want a save made from an old version refused, so that I never overwrite someone else's change.
51. As an Owner or Editor, I want loading the new version to keep my unsent Comment and a half-typed Label name, so that only the Card's own fields are replaced.
52. As a Member with a Card open that someone else removes from the Board, I want the dialog to stay open and say so, so that I can copy what I typed.
53. As a Member made a Viewer while typing, I want my text shown back to me, so that I can copy it.
54. As a Member removed from a Board while typing, or whose Board is deleted, I want my text shown on the page I land on, so that I can copy it.
55. As an Owner or Editor typing into a List that someone else removes, I want my text shown back to me, so that I can use it elsewhere.
56. As a Member typing into any field, I want updates to leave my text and cursor alone, so that I can finish what I am writing.

### Upgrading and running

57. As a Member of an existing Board, I want everything still there after the new version starts, so that we can carry on.
58. As a Member of an existing Board who is not its Owner, I want to be an Editor, so that I can do what I could before.
59. As a developer, I want the database upgraded when the application starts, so that no other step is needed.
60. As a developer, I want an empty Development database seeded with Dave and the two Comments, so that the new features can be tried at once.
61. As a developer with a Development database that already has data, I want Dave added if he is missing, so that a Viewer can be tried there too.
62. As a developer, I want what is done to Dave's membership to survive restarts, so that seeding does not undo an Owner's choice.

## Implementation Decisions

### Roles and access

- A membership has one of three roles: Owner, Editor or Viewer. What the task board calls the role "Member" becomes Editor. "Member" now means anyone on the Board.
- The rules say what each role may do: see (all three), change the Board and write Comments (Owner, Editor), be an Assignee (Owner, Editor), delete a given Comment (the Owner any, an Editor their own, a Viewer none), manage Members and delete the Board (Owner). The server and the browser app both use these rules.
- The server enforces this in one place that every request on a Board passes: a Viewer may only read, and any other request from a Viewer is refused as forbidden. A new endpoint is covered without asking for it. A non-Member still gets the same answer as for a Board that does not exist.
- A role is checked for a change while the Board's lock is held, and changing a role or removing a Member takes the same lock. So nothing from a new Viewer or a removed Member is written after the change to their membership. This is what the open ticket "Take the Board lock on every write" (`.scratch/task-board/issues/14-lock-the-board-on-every-write.md`) describes, and this work needs it done.
- Changing an Editor to a Viewer unassigns them from every Card of the Board, including Archived cards, in the same transaction, and raises those Cards' versions, as removing a Member does. Changing back restores no assignments.
- A save that would newly assign a Viewer is refused.

### Comments

- A Comment has a Card, an author (a User, not a membership, so that it outlives the membership), a text, the time it was written, and a mark for deletion. A Deleted comment is kept and never sent to a browser (ADR-0001).
- The text is plain, at most 2,000 characters and not blank. Line breaks are kept. It is never rendered as markup, also not in a confirmation dialog.
- Comments are listed oldest first. Times look like "28 Dec, 14:05" in the reader's time zone, with the year added for earlier years.
- Posting and deleting take effect at once, apart from the card dialog's Save. Neither changes the Card's version.
- Posting is allowed while the card dialog is out of date, as it overwrites nothing. It is refused for a Card no longer on the Board, and the text stays.
- Deleting asks for confirmation first. Deleting a Comment that is already deleted counts as done.
- The Board carries each Card's number of Comments, not counting Deleted ones. A Card's Comments are read separately, for the card dialog.
- In the new-comment field, Enter makes a new line; the button submits.
- Text typed there and not submitted is kept for that Card, after Save, Cancel or Escape alike, until the page is reloaded or the User signs out. Only that User sees it.

### Live updates

- ASP.NET Core SignalR, on the same server, with the same cookie sign-in (ADR-0002 holds: no tokens). The connection only carries signals from server to browser; nothing is changed through it.
- A signal says which Board changed and carries none of its content. The browser then reads the Board through the same API as before, so access rules stay in one place.
- The server signals the Users who are Members of the Board at that moment, plus anyone the change has just removed (for a Deleted board, those who were Members). A removed Member therefore hears of the removal and nothing after it.
- A signal is sent after every successful change to a Board, once the change is committed, from the same single place that checks the role. A refused request sends none.
- On a signal for the open Board, the browser reads it again. An older answer never replaces a newer one, and a burst of signals does not lose the last change.
- A read caused by a signal waits while the User is dragging a Card.
- The browser reconnects by itself, at short intervals and without giving up, also after a failed first attempt, and reads the open Board again each time it connects. SignalR's built-in automatic reconnect stops after a few attempts, so it needs a retry policy that does not.
- Losing access to the open Board no longer reloads the whole page, which would throw away typed text. The browser app goes to the "Board not found" page itself.
- A refused drag still says that the Card was not moved, but no longer asks the User to reload.

### The open card dialog

- When the Card's version on the server is newer than the one the dialog works from, the dialog says that the card was changed by someone else and offers to load the new version. This is so whether or not anything has been typed, and for Viewers too.
- Until the User loads it, the Card's fields in the dialog stay as they were. What may be chosen from (Lists, Labels, Members) and the Comments do update, without changing what the User has typed, ticked or chosen.
- Save and "Remove card" from an old version are refused, as before. Edits by two people are never merged.
- Loading the new version replaces the Card's fields. It keeps the unsent Comment and a half-typed Label name or rename.
- A Card archived by someone else leaves its dialog open, saying that the card is no longer on the board, with the typed text in place. Nothing can then be saved or submitted, and the dialog does not close by itself.
- The Assignee choices keep showing someone who is ticked but has since become a Viewer or been removed, so that they can be unticked.

### Typed text is never thrown away

- No update, and nothing another person does, discards text that has been typed and not saved. This covers the card dialog and the one-line forms alike.
- When the place where it was typed has to go (the User became a Viewer or was removed, the Board was deleted, or the List was removed), the text is shown back to the User to copy, until they dismiss it. It cannot be saved from there.
- A new Viewer's card dialog turns into the read-only one at once, with their unsaved text shown beside it.
- A removed Member is taken off the Board at once, card dialog included, and finds their text on the page they land on.

### What a Viewer sees

- The card dialog shows the fields as plain text with a Close button only, without `card-dialog-title`, `card-dialog-description` and `card-dialog-list`. A Checklist item shows in words or by an icon, not by colour alone, whether it is done.
- No add-card or add-list control, no List menu, no dragging, no Save or "Remove card", no comment field or delete button, no "Add a label" or "Assign a member".
- The Members and Archived cards dialogs open, without controls that change anything. The filter works as for anyone.

### API contract

Added or changed; everything else stays:

- **Members:** adding takes a role, Editor or Viewer. New: change a Member's role between those two (Owner only; the Owner's own role cannot be changed).
- **Comments:** list a Card's, add one, delete one.
- **Boards:** each Card carries its number of Comments.
- **Live:** the SignalR connection, open to signed-in Users only.

### Data, upgrade and seed

- The schema and data change through new migrations only; the existing ones stay as they are. They add Comments and turn every stored "Member" role into Editor. The Owner stays Owner. Nothing is lost.
- An empty Development database gets the seed data of both files, with Bob's Comment dated before Alice's.
- A Development database that already has data gets Dave only if no User `dave@example.test` exists. He is then also made a Viewer of the *Website relaunch* that Alice owns, if it is there and not deleted. Once the User exists, startup leaves him alone. It gets no seed Comments.
- Outside Development nothing is seeded.

### Verification contract additions

Beyond `FOLLOW-UP.md`: `comment-delete`, on the delete button inside `comment`. The text of `card-comment-count` is the number alone.

## Testing Decisions

A good test exercises behaviour that a User or caller can observe, through a public interface, and does not depend on how the code is arranged inside.

The product owner agreed to the two seams already in use:

1. **The server against a real PostgreSQL database** (the main seam): its HTTP API, and for live updates a real SignalR client connected to it. At least one such test is required. It covers:
   - **Roles:** every change on a Board is refused for a Viewer, found from the server's own route list so that later routes are covered; reading works; only the Owner changes roles; becoming a Viewer unassigns.
   - **Comments:** posting, listing, order, limits, counts, who may delete, that a Deleted comment is kept and not returned, and that the Card's version stays.
   - **Live updates:** each kind of change signals the Members; non-Members get nothing; a removed Member gets the one signal and no more; a refused request signals nothing.
   - **Upgrade:** a database built with today's migrations and filled with data, then started with the new version, keeps everything and has Editors.
   - **Seed:** the empty and the already-filled Development database, and that a second start changes nothing.
2. **The public functions of the rules**, with unit tests and no database: what each role may do, including who may delete which Comment.

Prior art: the signed-out access test, which takes the server's route list; the tests of simultaneous requests; the seed tests; and the unit tests of the role rules.

No browser tests: the product owner has a separate automated check. The screens are still to be tried in a real browser while building, with two Users signed in side by side. That walkthrough is the only check here of hidden controls, kept text, updates within 5 seconds and reconnecting, so it includes: typing in each kind of field while the other User changes, removes and demotes; stopping and starting the server with a Board open; and dragging while changes arrive.

## Out of Scope

- Editing Comments, restoring Deleted comments, and erasing anything permanently.
- Formatting, mentions and attachments in Comments.
- Viewers writing Comments.
- Presence, notifications, and any notice of who changed what, apart from the card dialog's message.
- Merging two people's edits of a Card.
- Telling apart two renames of one List or Label: the last one wins, as today.
- Live updates of the board overview.
- Transferring ownership, and Members leaving a Board on their own.
- Running more than one server.
- Browser tests.

## Further Notes

- While agreeing this, two readings of the product owner's answers were put to them and not corrected: the card dialog shows its message even when nothing has been typed, and typed text is kept everywhere, including one-line fields.
- The task-board spec's "Out of Scope" lists live updates. That no longer holds.
- The product owner's automated check should know that a Viewer's card dialog lacks the three test ids above.

### Defaults chosen while writing this spec

These were not discussed. Change any that are wrong.

- Comments sit below the Checklist in the card dialog.
- Closing a dialog or form yourself drops what you typed in it, as today. The unsent Comment is the exception.
- Surrounding blank space is trimmed from a Comment.
- The avatars in the Board's header include Viewers.
- Nothing on screen shows that the connection is lost.
- If Alice owns more than one Board called *Website relaunch*, Dave is added to each.

## Comments

Implemented on branch `comments-viewers-live-updates`, including the fixes from code review.

One addition to the API contract above: each card in the Archived cards response also carries its List's id, so that an unsent Comment can be shown back when that List is removed.
