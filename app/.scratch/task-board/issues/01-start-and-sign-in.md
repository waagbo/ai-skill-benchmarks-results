# 01: Start the app and sign in

**What to build:** Running the AppHost starts the whole application on `http://localhost:5080`, including PostgreSQL with migrations applied. A seeded User can sign in, stays signed in across a reload, and can sign out. Nothing but the sign-in page is available without signing in. This ticket also sets up the rules module and the unit and integration test projects.

**Blocked by:** None (can start immediately)

**Status:** resolved

- [x] `dotnet run --project src/TaskBoard.AppHost` is the only step needed with the .NET 10 SDK and Docker
- [x] In `Development`, an empty database is seeded with the three Users in `TASK.md`
- [x] Sign-in uses an HttpOnly same-site cookie and works over plain HTTP on localhost (ADR-0001)
- [x] State-changing requests without anti-forgery protection are rejected
- [x] Repeated failed sign-ins lock the User out; a failed sign-in shows a clear message
- [x] API endpoints other than sign-in refuse anonymous requests
- [x] Database data, database password and sign-in cookie validity survive a restart
- [x] The sign-in form and sign-out carry the `data-testid` attributes in `TASK.md`
- [x] An integration test signs in through the API against a real PostgreSQL database
