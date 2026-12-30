# 01: Sign in and see your Boards

**Spec:** `.scratch/task-board/spec.md`. Also read `TASK.md`, `GLOSSARY.md` and `reference/`.

**Blocked by:** None (can start immediately)

**Status:** resolved

**What to build:** One command starts the database and the application with seed data. A User signs in, sees the Boards they are a Member of, creates a new one and signs out. This ticket also sets up the solution and both test seams.

- [x] `dotnet run --project src/TaskBoard.AppHost` starts everything with no other step, and the app answers on `http://localhost:5080`
- [x] Blazor WebAssembly and its API are served from the same address, on the stack in `TASK.md`
- [x] EF Core migrations apply in `Development`, and all seed data in `TASK.md` is inserted only when the database is empty
- [x] Data is still there after restarting the AppHost
- [x] Sign-in uses ASP.NET Core Identity with an HttpOnly, SameSite=Strict cookie (Secure over HTTPS) and anti-forgery protection
- [x] Repeated failed sign-ins lock out temporarily, and the failure message does not reveal whether the email exists
- [x] Nothing but the sign-in page is available without signing in, in the UI and the API
- [x] The overview shows only the User's Boards, including an empty state from which a first Board can be created
- [x] The creator of a Board is its Owner, and the Board starts with no Lists and the five reference Labels
- [x] The `data-testid` attributes for sign-in, sign-out, Board tiles and Board creation match `TASK.md`
- [x] Integration tests run the API against a real PostgreSQL database, and a unit test project for the rules exists

## Answer

Implemented in commit 84454e6 ("Sign in and see your Boards"), merged into `task-board` with merge commit 10d33b2.
