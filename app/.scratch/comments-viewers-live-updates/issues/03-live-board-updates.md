# 03: The open Board updates live

**What to build:** When someone changes a Board, everyone else who has it open sees the change within 5 seconds without reloading. Uses SignalR, as described under "Live updates" in the comments-viewers-live-updates spec. The dialogs are ticket 06, and typed text that can no longer be saved is ticket 07.

**Blocked by:** None (can start immediately)

**Status:** resolved

- [ ] A change by one User to Lists, Cards, their order, Labels or Members shows on another's open Board within 5 seconds
- [ ] After any successful request that changes a Board, the server tells its current Members, and anyone who has just stopped being one, sending only the Board's id; this is done in one place for all Board requests, so that new ones are covered
- [ ] The browser app then reads the Board again through the API
- [ ] The connection requires sign-in and carries messages from the server only
- [ ] A removed Member, and everyone on a Deleted board, is told the Board is not found, also with a dialog open, and hears nothing more about it
- [ ] Signing out sends the User's other open pages to sign-in
- [ ] The filter stays as set, and keyboard focus stays where its element still exists
- [ ] An update that arrives during a drag is applied when the drag ends
- [ ] An update does not clear or close the field for a new Card, a new List or a List's new name while what it belongs to is still there
- [ ] Messages that arrive during a read lead to one more read, not one each
- [ ] After the connection drops or the server restarts, the browser app reconnects by itself and reads the Board again
- [ ] Integration tests with two connected Users show each kind of change reaching the other within 5 seconds, that a non-Member hears nothing, that a removed Member hears of the removal and nothing after, that a refused request tells nobody, and that a signed-out connection is refused
- [ ] Tried in a real browser with two Users side by side

## Comments

Resolved on branch `comments-viewers-live-updates`.
