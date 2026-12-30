# 05: See others' changes within 5 seconds

**What to build:** When someone changes a Board, everyone else who has it open sees the change within 5 seconds without reloading, through ASP.NET Core SignalR. The server only signals that the Board changed, and the browser reads it again through the same API. A lost connection recovers by itself. Part of the comments-viewers-live-updates spec (`.scratch/comments-viewers-live-updates/spec.md`).

What an open card dialog does about a changed Card is ticket 06. Keeping typed text when its field has to go is ticket 07.

**Blocked by:** task-board 14, "Take the Board lock on every write" (`.scratch/task-board/issues/14-lock-the-board-on-every-write.md`)

**Status:** resolved

- [ ] Every successful change to a Board signals its Members, once committed, from the same single place for all Board requests, so a new endpoint is covered without asking
- [ ] A refused request signals nothing
- [ ] A signal names the Board and carries none of its content
- [ ] The connection needs the sign-in cookie, and nothing can be changed through it
- [ ] Non-Members get no signals; a removed Member gets the signal of the removal and no more; the Members of a Deleted board hear of the deletion
- [ ] The open Board shows others' changes to Lists, Cards, Labels and Members within 5 seconds
- [ ] Open "Members" and "Archived cards" dialogs update too
- [ ] A removed Member, or anyone with a Deleted board open, is taken away from the Board at once
- [ ] An update leaves the filter, scroll position, keyboard focus and anything being typed as they were
- [ ] An older answer never replaces a newer one, and a burst of changes does not lose the last
- [ ] While a Card is being dragged, the Board waits for the drop before updating
- [ ] A refused drag says the Card was not moved, without asking the User to reload
- [ ] The browser reconnects at short intervals without giving up, also after a failed first attempt, and reads the Board again on each connection
- [ ] There are no notifications, no presence and no connection indicator
- [ ] It works when started through the AppHost on `http://localhost:5080`
- [ ] Integration tests against a real PostgreSQL connect a real SignalR client and cover who is signalled and when
- [ ] `docs/development.md` says how a change reaches an open screen

## Comments

Resolved on branch `comments-viewers-live-updates`.
