# 01: Start the app and sign in

Spec: `.scratch/task-board/spec.md`

**What to build:** One command starts the database and the application. A seeded User signs in, sees the top bar and signs out. Nothing else is reachable without signing in. This ticket also lays out the modules named in the spec and sets up both kinds of test.

**Blocked by:** None (can start immediately)

**Status:** resolved

- [ ] `dotnet run --project src/TaskBoard.AppHost` starts PostgreSQL and the application on `http://localhost:5080`, needing only the .NET 10 SDK and Docker, with no other step such as trusting a certificate.
- [ ] A second start works against the data from the first.
- [ ] The schema is managed by migrations, applied at startup.
- [ ] In `Development`, an empty database is seeded with Alice Berg, Bob Lind and Carol Dahl.
- [ ] The sign-in form has `login-email`, `login-password` and `login-submit`. The sign-out control has `logout`.
- [ ] Sign-in survives a reload.
- [ ] Wrong password, unknown email and locked sign-in give the same message. Five wrong passwords lock sign-in for 5 minutes.
- [ ] The session cookie is `HttpOnly`, `SameSite=Strict`, `Secure` over HTTPS, and ends after 8 idle hours. No token is in browser storage.
- [ ] Every state-changing request, including sign-in, requires an anti-forgery token.
- [ ] Without a session, other pages lead to sign-in, the API answers "not signed in", and there are no anonymous health or API description endpoints.
- [ ] Security headers are set as in the spec, and the application runs without content security policy violations.
- [ ] The top bar matches the screenshots. Interactive elements are Fluent UI components.
- [ ] API tests run against a throwaway PostgreSQL and cover sign-in, sign-out, lockout, anti-forgery and refusal without a session.
- [ ] A unit test project for the Rules module exists and runs.

## Answer

Implemented on branch `task-board`, commit efe2001.
