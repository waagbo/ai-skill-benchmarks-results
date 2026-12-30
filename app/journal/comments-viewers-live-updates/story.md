# Story: Comments, viewers and live updates

Status: done
Category: enhancement

## Story

Teams that use the task board can discuss a card on the card itself, and let people follow a board without being able to change it. Everyone who has a board open sees the others' changes without reloading, and never loses what they are typing to them.

## Functional Requirements

The rules in `journal/task-board/story.md` still apply, except where this story says otherwise.

### Roles

- Each person on a board is its owner, an editor or a viewer.
- Only the owner adds and removes members, changes their roles and deletes the board.
- Editors can do everything else.
- Viewers only read: the board, cards, comments, members and archived cards.
- Viewers can use the filter.
- Viewers see no control that changes the board.
- The server refuses every change by a viewer.
- The owner chooses editor or viewer when adding a member; the form starts on "Editor".
- The owner can change that role later; the owner's own role cannot change.
- The members dialog shows everyone's role.
- A card can be assigned to any member, viewers included, and a role change keeps assignments.

### Comments

- The owner and editors can write comments on a card.
- A comment is plain text, and its line breaks are kept.
- The card dialog shows comments oldest first, with author, date and time in the reader's local time.
- A card without comments says that it has none.
- A submitted comment is stored at once, and stays if the dialog is cancelled.
- Posting or deleting a comment keeps the other unsaved changes in the dialog.
- Save is refused with a message while the comment field holds unposted text.
- Comments cannot be edited.
- The owner and editors can delete their own comments.
- The owner can delete any comment.
- Deleting a comment asks for confirmation.
- A deleted comment disappears for everyone and stays in the database.
- Deleting a comment that someone else just deleted is not an error.
- A card on the board shows its number of comments, when it has any.
- A removed member's comments stay, with their name.
- On an archived card, comments can be read, but not written or deleted.
- A new or deleted comment never makes someone else's save or drag fail.

### Live updates

- A change to a board shows within 5 seconds for everyone who has it open, without a reload.
- This includes lists, cards, labels, comments, members and roles, also in open dialogs.
- An update never clears typed text or the filter, moves the focus, or interrupts a drag.
- An update does not close an open form, menu or dialog, unless a rule below says so.
- An open card without unsaved changes shows the new version.
- An open card with unsaved changes keeps them, says someone else changed the card, and offers to load the new version.
- Saving never overwrites someone else's change.
- New and deleted comments show in an open card, also while it has unsaved changes.
- If a list is removed while someone types in it, a message keeps the typed text on screen.
- A role change applies at once.
- Someone made a viewer while typing keeps the text on screen, is told why, and cannot save it.
- A removed member gets no more updates, and is taken to the overview with a message.
- When a board is deleted, everyone who has it open is taken to the overview with a message.
- While the server cannot be reached, an open board says that it may be out of date.
- It then recovers by itself, and keeps typed text.
- A browser tab that comes back to the front is up to date within 5 seconds.

### Sessions

- A session ends after 15 minutes in which the person neither typed nor clicked.
- Updates that the app fetches by itself do not keep a session alive.
- A session still ends 8 hours after sign-in.
- When a session ends, an open board goes to the sign-in page within 5 seconds, and unsaved text is lost.
- If someone else signs in on the same browser, an open board shows nothing for them and goes to the sign-in page.

### Existing data

- The new version upgrades an existing database and keeps everything in it.
- Owners stay owners, and all other members become editors.
- In `Development`, Dave is added when no user has Dave's address, as a viewer of *Website relaunch*.
- A later start changes nothing about an existing Dave.
- Only an empty database gets the seeded comments.

### Limits

- A comment has up to 2,000 characters, and cannot be empty or only spaces.
- The number of comments is not limited.

### Screens

- Everything new works with the keyboard.
- A comment that could not be stored stays in the field, with the reason.

### What to build first

Upgrade an existing database, write a comment on a card, and find it and the count there after a reload.

### Not in this version

- Comments by viewers, editing comments, or restoring deleted ones.
- Formatting, attachments or mentions in comments, or filtering by comment text.
- Presence or notifications.
- Live updates of the board overview.
- An audit record.
- External sign-in or a separate identity server.
- Phone and tablet layouts.

## Technical Requirements

The structure is in `docs/architecture.md`, the tests are in `docs/testing.md`, and `docs/adr/0001-tech-stack.md` applies. `TASK.md` and `FOLLOW-UP.md` are part of this story, and their verification contracts are followed exactly.

### Live updates

- The client asks every 2 seconds, with ordinary API requests; no push connection and no added library.
- Each change raises a revision number on the board, and the client reloads only when it has risen.
- The next check waits until the last one is answered or given up.
- Update ADR 0001, which says there are no live updates.

### Login and security

- Sign-in stays as ADR 0001 describes it.
- Requests that the client sends by itself, including the reloads after a check, do not renew the session.
- On typing or clicking, the client renews the session, at most once a minute.
- The server checks the role under the board lock in `ChangeBoardAsync`.
- A viewer's change gets 403; someone not on the board still gets "not found".
- The server sets the author and time of a comment.

### Data

- Change the schema with new migrations only.
- An integration test fills a database with the current schema, upgrades it and finds everything kept.
- For an existing database, *Website relaunch* is the oldest undeleted board of that name that Alice owns.
- If there is no such board, Dave is added without one.
