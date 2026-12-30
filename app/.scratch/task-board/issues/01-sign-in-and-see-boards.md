# 01: Sign in, see your boards, sign out

**What to build:** One command starts the database and the application. A seeded user signs in with email and password, sees the names of the boards they belong to, and signs out. This is the first path through every layer, so it also sets up the solution and the two test seams described in the spec.

**Blocked by:** None (can start immediately)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] `dotnet run --project src/TaskBoard.AppHost` starts PostgreSQL and the application on `http://localhost:5080`, on a machine with only the .NET 10 SDK and Docker, with no trusted development certificate
- [ ] The solution uses .NET 10, .NET Aspire 17, Blazor WebAssembly and Fluent UI Blazor 5.1
- [ ] Database migrations are applied automatically at startup, and data survives a restart of the AppHost
- [ ] In `Development`, an empty database is seeded with the three users from `TASK.md`, the board *Website relaunch* and its members
- [ ] Sign-in uses ASP.NET Core Identity with an HttpOnly, SameSite=Strict cookie, marked Secure when served over HTTPS
- [ ] State-changing requests, including sign-in and sign-out, are refused without an anti-forgery token
- [ ] A failed sign-in shows one message that does not reveal whether the email exists
- [ ] The overview shows one tile per board the user belongs to, ordered by name. Carol sees none
- [ ] Without signing in, only the sign-in page is available: other pages lead to it, the API refuses, and no health or diagnostic endpoint is anonymous
- [ ] The attributes `login-email`, `login-password`, `login-submit`, `logout` and `board-tile` are present
- [ ] The header matches the reference, and the sign-in page and overview follow its style
- [ ] Integration tests start the application through the AppHost with a throwaway PostgreSQL database and cover sign-in, sign-out, anonymous access and which boards each user sees
- [ ] There is a place for the board rules, with no UI or database, and a unit test project for them

## Answer

Built in `620bb8d`. Solution layout, both test seams and sign-in are in place. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
