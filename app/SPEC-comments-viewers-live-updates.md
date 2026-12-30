# Spec Delta: Comments, viewers and live updates

Status: implemented (approved by the product owner, 2026-12-29)

A change to `SPEC.md` (V1). `FOLLOW-UP.md` is the input: its features, `data-testid` table and seed data
apply exactly as written and are not copied here. Everything in `TASK.md` and `SPEC.md` still holds
unless this document changes it.

## Objective

Teams already use the board. They need to discuss cards, to let some people follow a board without
changing it, and to see each other's changes without reloading. The boards already in the database must
survive the upgrade.

## Product decisions (from the product owner, 2026-12-29)

| Topic | Decision |
|---|---|
| Roles | Owner, Editor and Viewer. The Owner manages members and their roles and can delete the board. Editors can do everything else. Viewers only read. |
| Comments by viewers | No. Viewers read comments only. |
| Deleting comments | People delete their own; the board's Owner deletes any. Comments cannot be edited. |
| Assignees | A card can have several, and only members of the board. Viewers are members. |
| Changes by others while editing | Never throw away what someone is typing. Keep the input, say that someone else changed the card, and let them load the new version. |
| Live updates | The board just updates. No presence and no notifications. A lost connection recovers by itself. |
| Signed in while watching | Left to the recommendation: the V1 session limits stand. |
| Verification contracts | Follow those in `TASK.md` and `FOLLOW-UP.md` exactly. |
| Reference screenshots | Follow the layout and the information shown. Pixel-perfection is not needed. Fluent UI components win over the screenshot. |

## Current behaviour

- Roles are Owner and Member (`SPEC.md`, Product decisions). The server checks membership, and checks
  the role only for managing members and deleting a board.
- Cards have no comments.
- Others see a change after a reload (`SPEC.md` lists live updates as out of scope). A stale save, drag,
  archive or restore of a card is refused with an offer to reload.

## New behaviour

### Roles and viewers

- **Member** is renamed **Editor**. A board still has exactly one Owner, its creator.
- In the Members dialog the Owner chooses Editor or Viewer when adding someone (Editor is preselected)
  and can change it later. The Owner's own role cannot be changed.
- A viewer sees the lists, cards, card dialog, comments, member list and archived cards, and can filter.
- A viewer sees no control that changes the board: no adding, renaming, moving or removing lists or
  cards, no dragging, no Save, Remove card or Restore, no label or assignee editing, no writing or
  deleting comments. The card dialog shows its values as text, with a Close button. Members and Archived
  cards stay as buttons, because they open something to read.
- The `data-testid` attributes go only on elements that match their description in the contract. A
  viewer's dialog is still `card-dialog`, but its read-only text is not an "editable field" and carries
  no `card-dialog-title` or `card-dialog-description`.
- The server enforces this on every request: a viewer gets 403 on every change, a non-member still 404.
  The role is read at the time of the change, so a new role applies at once.
- Changing a role does not touch cards. Viewers can be assigned like any member.

### Comments

- The card dialog lists the comments, oldest first, each with the author's name, the date and time (in the
  browser's time zone, as `28 Dec 2026, 14:05`) and the text with its line breaks.
- Editors and the Owner write them: a text field and a submit button. A comment is plain text of 1 to
  2,000 characters.
- Submitting stores it at once. The dialog stays open and unsaved edits stay as they are. Cancel does not
  take a comment back. Text not yet submitted is discarded on Save or Cancel, like any other unsaved input.
- **Deleting.** An Editor can delete their own comments, the Owner any comment. A Viewer can delete none,
  including comments written before becoming a viewer. Delete asks for confirmation, then takes effect at
  once, without Save. The comment disappears from the app and from the count. It stays in the database,
  as removed lists and deleted boards do, and there is no screen to restore it.
- There is no editing.
- Adding or deleting a comment does not raise the card's version, so it never causes another person's
  save to be refused.
- The comment section sits below the Save row. This leaves the layout of `reference/card.png` as it is and
  shows that comments are not part of Save.
- On the board, a card with comments shows an icon and the number. `card-comment-count` contains only the
  number. The text filter still searches titles and descriptions only.
- Comments stay with an archived card and return when it is restored. Comments by someone since removed
  from the board stay, with their name.

### Live updates

An open board shows other people's changes within 5 seconds, without reload: cards, lists, labels,
members, roles, comments and the Archived cards window. Losing access (removed, or board deleted) shows
the "no longer available" message without the user having to do anything.

An update does not disturb the user: the filter, scroll position, open windows, open forms and typed text
stay, and an update arriving during a drag is applied after the drop. There is no presence display and no
notification. The board overview is not live.

**Lost connection.** When the network or the server is gone, the board keeps what it shows and keeps
trying. Within 5 seconds of the connection returning it is up to date, with no reload, and typed text is
still there. An action tried in the meantime fails with the V1 message that the server cannot be reached.

**Open card dialog.** New and deleted comments show in it. When someone else changes the card:

- With no unsaved input, the dialog shows the new values.
- With unsaved input, the input stays, a message says that someone else changed the card, and **Reload**
  loads the new version, replacing the unsaved card edits. A comment being written survives Reload.

"Unsaved input" is anything typed or chosen and not yet sent, including an unfinished comment, checklist
item or label name.

**When typed text can no longer be sent** (the card was archived, its list removed, the user became a
viewer or lost access), it stays on screen, with a message saying why, until the user closes it. It can
be copied but not sent.

The version rule of `SPEC.md` is unchanged: a stale change is still refused by the server.

### Upgrading an existing database

- New migrations only; the two existing ones stay as they are. They are applied at startup.
- All boards, lists, cards (archived too), labels, checklists, assignees, accounts and sessions are kept.
- Every Member becomes an Editor. Owners stay Owners.
- No comments are added to an existing database.
- In `Development`, if `dave@example.test` is missing from the database, the account is created and added
  to the seeded *Website relaunch* as Viewer, if that board still exists. Both happen together or not at
  all. If the account exists, nothing is changed, so a restart never undoes what the Owner did later.
- An empty `Development` database gets the V1 seed, Dave and the two comments.

## Technical approach

- **No new dependencies.** The client asks the server every 2 seconds for the board's *revision*, a number
  that goes up in the same transaction as every change to the board, and fetches the board only when it
  has moved. All changes already pass through one board lock (`Data/BoardLock.cs`), which is where it is
  raised. Compared with SignalR or server-sent events this needs no open connections, each check is
  authorised like any other request, and recovering from a lost connection is just the next check. A
  check that gets no answer is given up after a few seconds, so that it cannot hold back the next one.
- **Sessions.** The requests the page makes by itself do not count as use, so an open board still signs
  out after 8 hours without use. When such a request finds the session ended, the page says so and offers
  sign-in; it does not navigate away and lose typed text.
- **Where it goes.** `Features/Comments` for the new endpoints; role rules in `Domain/BoardPermissions`;
  stack, commands, structure and code style as in `SPEC.md`.

**Build order:** roles and upgrade, then comments, then live updates, which covers both.

## Testing

As in `SPEC.md` (test first, no browser tests in the repository), plus:

- Unit: what each role may do, including who may delete a comment; comment limits; when an open dialog
  updates and when it warns.
- Integration (real PostgreSQL): a database migrated to the V1 schema and filled with V1 data is upgraded
  by starting the new app; every change endpoint as a viewer (403) and as a non-member (404); every change
  raises the revision; background requests do not extend a session.
- By hand, with two or three browser sessions: the 5 seconds, a stopped and restarted server, typed text
  surviving updates, and the viewer's screens. Also an upgrade of a database made by running the V1 app
  itself.

## Success Criteria

1. Starting the new version on a V1 database keeps all of its data, turns every Member into an Editor and,
   in `Development`, adds Dave as a viewer. A second start changes nothing.
2. An empty `Development` database gets exactly the seed data of `TASK.md` and `FOLLOW-UP.md`.
3. The verification contracts of `TASK.md` and `FOLLOW-UP.md` hold exactly.
4. A comment submitted by Bob is stored without Save, shows Bob's name and the time, raises the card's
   count, and is still there after a restart.
5. Bob can delete their own comment and gets 403 on Alice's. Alice, as Owner, can delete either. A deleted
   comment leaves the dialog and the count, also in other sessions.
6. Dave sees all of *Website relaunch* and no control that changes it. Calling any change endpoint with
   real ids gets 403 and changes nothing.
7. Only the Owner can add members, change roles, remove members and delete the board; others get 403.
8. With the same board open in two sessions, a change in one shows in the other within 5 seconds without
   reload, including a change of the other person's role.
9. After the server has been stopped and started again, an open board catches up by itself, without
   reload or a new sign-in.
10. With unsaved input in a card dialog, a change by someone else leaves the input in place and shows the
    message; Reload then shows the new version.
11. The V1 success criteria still hold, except that for the references (criterion 10) layout and
    information count, not pixels, and Fluent UI components win.
12. Build without warnings; all tests and the format check pass.

## Boundaries

Added to those in `SPEC.md`:

- **Always:** check the role on the server for every change; keep existing data through the upgrade.
- **Never:** edit or remove an existing migration; permanently delete comments; let an update from the
  server replace typed text.

## Out of Scope (Deferred)

- Editing comments: not wanted.
- Restoring deleted comments: not requested; the data is kept.
- Presence, mentions, notifications and unread markers: not wanted.
- Live updates of the board overview: the request is about an open board.
- Merging two people's edits to one card: not requested.
- Transferring ownership or having several owners: unchanged from V1.

## Open Questions

None blocks planning. Two readings of the comment deletion rule; the default applies unless changed.

1. **A viewer's earlier comments.** "People delete their own" meets "viewers only read". Default: a viewer
   cannot delete them; the Owner can.
2. **What "delete" means.** Default: gone from the app but kept in the database, like removed lists and
   deleted boards, rather than erased.
