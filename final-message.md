All your points are in place, committed on `main` in seven steps and not pushed. The 13 integration tests pass on a fresh clone, and my 30-step browser run passed on the finished code.

- **Archive:** "Remove card" now archives the card. **Archived cards** on the board lists what was removed, and **Restore** puts a card back at the end of its old list with everything on it.
- **Roles:** the owner manages members and can delete the board, with a confirmation step. Members can do everything else. Members are added by the email address of an existing user, with no registration, email or password reset.
- **Edit conflicts:** if someone else changed, moved or removed the card while you had it open, your save is refused and you're offered **Reload card**. Reloading discards what you had typed, and the message says so.
- **Safe defaults:** outside `Development` the session cookie requires HTTPS. The app can't be framed by other sites and only answers to `localhost` host names. I didn't run it in production mode.

**How I read "nothing is deleted permanently"**
- **Boards:** deleting one hides it from everyone. The owner can restore it under **Deleted boards** on the boards page.
- **Checklist items:** removed items stay in the database, but there's no screen to bring them back.
- **Removed members:** their card assignments are hidden and come back if you add them again.
- **Not covered:** there's no edit history. Changing a title or description replaces the old text, and unticking a label or assignee just removes it.

If you want history or restorable checklist items too, that's a further piece of work.

**Before any deployment** (also noted in the README) you'd need a way to create users, since only `Development` seeds any. You'd also need HTTPS, the real host name in `AllowedHosts`, and encryption for the session-signing keys stored in the database.

The two new buttons on the board bar aren't in the reference design. With a long board name or a narrower window, the filter wraps to a second line. I removed my test data, so your next start seeds fresh.
