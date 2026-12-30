# 02: Board overview

**What to build:** A signed-in User sees the Boards they are a Member of, creates a new one (becoming its Owner) and opens a Board to see its name and Members.

**Blocked by:** 01

**Status:** resolved

- [x] The overview lists only the User's Boards, and a new Board can be created from it
- [x] Seed data includes *Website relaunch* with its Owner and Member
- [x] A non-Member gets the same "not found" answer as for a Board that does not exist
- [x] The `data-testid` attributes for board tiles, board creation and board title are present
- [x] Unit tests cover access by role; an integration test covers refusal of a non-Member
