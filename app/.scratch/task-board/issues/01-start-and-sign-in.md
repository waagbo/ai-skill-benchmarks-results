# 01: Start the app and sign in

**What to build:** One command starts the database and the web application. A seeded User signs in with email and password, sees a signed-in page and signs out. This is the first code in the repository, so it also sets up the solution and both kinds of test.

**Blocked by:** None (can start immediately)

**Status:** resolved

Spec: `../spec.md`. The `data-testid` attributes and seed data are defined in `TASK.md`.

- [ ] `dotnet run --project src/TaskBoard.AppHost` is the only step, and the application answers on `http://localhost:5080`
- [ ] One host serves the Blazor WebAssembly client, using Fluent UI Blazor 5.1, and its API; the schema is applied by migrations
- [ ] In `Development`, an empty database gets the three seeded Users
- [ ] `login-email`, `login-password`, `login-submit` and `logout` work as `TASK.md` describes
- [ ] Signed-out visitors are sent to sign-in, and the API answers 401
- [ ] The session cookie, cross-site request forgery protection and lockout follow the spec, and a failed sign-in does not reveal whether the email exists
- [ ] Data and sessions survive a restart
- [ ] An integration test signs in through the API against a real PostgreSQL database, and a unit test project for the domain rules runs

## Comments

Implemented on branch `task-board` (6303b09); review fixes in a591e64.
