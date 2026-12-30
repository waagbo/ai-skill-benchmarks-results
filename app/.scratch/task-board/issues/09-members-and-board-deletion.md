# 09: Members and board deletion

**What to build:** The Owner adds a Member by the email address of an existing User, removes Members, and deletes the Board. All Members can see who the Members are.

**Blocked by:** 02

**Status:** resolved

- [x] An unknown email address gives a clear message; no email is sent
- [x] The Owner cannot be removed or changed
- [x] A removed Member can no longer see the Board
- [x] Deleting asks for confirmation; the Board is hidden from everyone but its data is kept (ADR-0002)
- [x] The server refuses these actions from ordinary members, covered by an integration test
