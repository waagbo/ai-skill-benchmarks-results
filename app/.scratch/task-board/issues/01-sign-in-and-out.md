# 01: Sign in and out

**What to build:** One command starts the whole application, database included. A seeded User signs in with email and password, lands on a still empty board overview under the header from the screenshots, and signs out. Nothing else is reachable without signing in. This is the first ticket of the task-board spec, so it also sets up the parts described there (AppHost, API server, browser app, shared rules library) and both test seams. See ADR-0002.

The database keeps its data between runs and the seed only runs on an empty database, so later tickets that extend the seed need the development database emptied to show it.

**Blocked by:** None (can start immediately)

**Status:** resolved

- [ ] The start command in the verification contract of `TASK.md` starts everything on a machine with only the .NET 10 SDK and Docker, without needing a trusted developer certificate, and the web application answers on the contract's address
- [ ] Migrations are applied at start-up, and in `Development` an empty database is seeded with the three Users, their names and password
- [ ] The database keeps its data when the AppHost is stopped and started again
- [ ] A User can sign in and sign out, and stays signed in after a reload
- [ ] A failed sign-in does not reveal whether the email or the password was wrong, and repeated failures lock sign-in for a while
- [ ] Without signing in, every page leads to sign-in and every API request except sign-in is refused
- [ ] The cookie is HttpOnly and SameSite, is Secure outside `Development`, and no token is held in browser storage
- [ ] A request that changes data is refused without anti-forgery protection
- [ ] The sign-in and sign-out elements carry the `data-testid` attributes from the contract
- [ ] Interactive elements are Fluent UI components
- [ ] Integration tests run against a real PostgreSQL database and cover sign-in and refusal when signed out
- [ ] The shared rules library and its unit test project exist

## Comments

Resolved on branch `task-board`.
