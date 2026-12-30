# 02: Harden sign-in

**What to build:** Sign-in resists password guessing and unattended or copied sessions.

**Blocked by:** 01 (Sign in, see your boards, sign out)

**Status:** resolved

**Spec:** `../spec.md`

- [ ] Five failed sign-ins lock the user for five minutes, with the same message as any other failed sign-in
- [ ] The session cookie ends when the browser closes, and there is no "remember me"
- [ ] A session expires after 30 minutes without activity and at most 8 hours after sign-in
- [ ] Sessions are recorded on the server, so a copied cookie stops working after sign-out
- [ ] When a session has ended, the next action leads to the sign-in page
- [ ] Responses carry security headers, including a Content-Security-Policy as strict as Blazor WebAssembly and Fluent UI allow, and the screens still work under it
- [ ] Integration tests cover lockout and the use of a cookie after sign-out

## Answer

Built in `b825d92` (merged at `170a006`). Idle and 8-hour expiry have unit tests but no integration test. Later review fixes: `9a8b00d`, `194b752`. Integrated on branch `task-board`.
