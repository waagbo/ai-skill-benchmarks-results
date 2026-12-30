The whole spec is built on the local branch `task-board` (head `9c23733`). All 13 tickets and the spec are marked resolved, and all 241 tests pass (68 rules tests, 173 API tests). There's no git remote, so I didn't open a PR, and `main` is untouched. Start it with `dotnet run --project src/TaskBoard.AppHost`.

## Check these before relying on it

- **Firefox is completely untested**, including drag and drop, because this network blocks its download.
- **No-certificate startup:** stock Aspire tries to trust a development certificate on `dotnet run`, which the spec forbids. An internal Aspire setting (`_AspireSuppressCliRunHook`) turns that off. It's only tested on Linux and could break in an Aspire upgrade, so try a first run on Windows or macOS if those matter.
- **Browser coverage:** the full check from an empty database ran in Chrome and Edge *before* the review fixes. Afterwards, the main flows were rechecked in Chrome only.
- **Your automated check:**
  - The card dialog's List field is a Fluent dropdown rather than a `<select>`, and Playwright's `getByRole('option')` doesn't find its options. Clicking the field and then the option's text works.
  - The card dialog has the role `alertdialog`, not `dialog`.
- **Keyboard:** Space or the arrow keys open the List dropdown, but Enter doesn't.
- **Fluent UI deviation:** the "Reload" link in the crash banner is a plain link, because Fluent may not be able to render once the app has crashed.
- **A choice for you:** a new Card that doesn't match the active filter is hidden at once, although the List's count goes up. The spec doesn't cover this.

## Standards
No breaches of documented standards. The findings were judgement calls about maintainability:

- Repeated code: the Board locking steps, seed names, a test helper, name forms, the Label colour class, unique-name renaming and pending-change handling.
- One unnecessary second query for Due dates.
- Some leftover empty code and `partial` declarations, plus three small naming and placement nits.

All are fixed except the Due date query. Removing it would make shared Card code depend on one feature, to save one small query.

## Spec
No requirements were missing. All five findings are fixed:

1. **Parallel password guesses got past the lockout:** after 40 wrong guesses, the correct password still worked.
2. Response time revealed that a locked account existed.
3. A NUL character in the sign-in email caused a server error.
4. A Member being removed could still get a pending change saved.
5. Names and descriptions rejected pasted tabs, which the spec didn't ask for.

**Summary:** Standards had 11 findings, the most widespread being the repeated locking code. Spec had 5, the worst being the lockout bypass.

## Your machine
- The repo is now checked out on `task-board`. I committed your previously untracked `.scratch/`, `docs/`, `GLOSSARY.md` and `CLAUDE.md` there, so they'll disappear from the folder if you switch to `main`.
- The agent worktrees and their branches are removed.
- Microsoft Edge and an Aspire cache (`~/.aspire`) were left installed. An early experiment also left a partly trusted development certificate for this user account.
