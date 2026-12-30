# 14: Take the Board lock on every write

**What to build:** Every request that changes something on a Board holds the Board's lock without its endpoint asking, so a new endpoint cannot forget it. Today each handler calls `db.LockBoardAsync` itself (see `docs/development.md`). Before they did, simultaneous moves left two Cards or two Lists on one position. An endpoint filter on `MapBoard()` (`Server/Api/BoardAccess.cs`) can open the transaction for every request other than GET, commit it when the handler succeeds and roll it back when it refuses or throws.

Label, Member and Board changes will wait for each other too, which is fine for a small team. A handler that catches a failed save cannot query again inside the same transaction.

**Blocked by:** None (can start immediately)

**Status:** resolved

- [ ] Every non-GET request under `/api/boards/{boardId}` holds the Board lock before its handler reads anything
- [ ] A refused or failed request changes nothing
- [ ] No handler on a Board opens its own transaction or takes the lock itself
- [ ] A request from a non-Member, or for a Board that does not exist, gets the same 404 as before
- [ ] An integration test covers every such route without naming each one, as `AccessTests` does for signed-out requests, and fails for a route that does not wait for the lock
- [ ] The existing tests for simultaneous requests pass
- [ ] `docs/development.md` no longer asks endpoints to take the lock

## Comments

Resolved on branch `comments-viewers-live-updates`.
