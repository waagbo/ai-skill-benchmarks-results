All 16 tasks are built and committed on `main`, and nothing is pushed. `dotnet run --project src/TaskBoard.AppHost` serves the app on `http://localhost:5080`. It also worked from a fresh clone with an empty home folder and package cache, though the Docker image was already on this machine.

**Verification**
- All 168 tests pass (89 unit, 79 integration against real PostgreSQL), the build has no warnings and the format check passes.
- A Playwright run driven by the `TASK.md` test ids passed every step.
- axe-core found no WCAG 2.2 AA violations on the screens and dialogs it scanned.
- I also checked moving a card by keyboard only, the 1024 px layout, and card and list order after a restart.

`tasks/verification.md` lists each success criterion and how it was checked. There are 20 commits since the spec: the plan, one per task, and three sets of fixes.

**Please check yourself**
- **Drag a card with your mouse.** The browser draws the floating card, and my headless screenshots can't show it. I only confirmed that the card is tilted when the browser captures it.
- **Firefox, Edge and a screen reader** were not tested.

**Deviations from the Fluent component rule**
- One plain HTML link, **Reload** in the crash bar in `index.html`. It appears when Blazor itself has failed, so no component can render there.

Drag and drop uses `FluentDragContainer`, because `FluentSortableList` downloads a script from a CDN. Where Fluent looks different from the screenshots, such as the arrow on the `…` menus or the avatar colours, I kept Fluent's look, as you asked.

**Choices I made without asking**
- **A small script of my own, `wwwroot/js/keys.js`** (not a library). Without it, Esc with the **List** dropdown open closed the card dialog and lost your edits, and Enter didn't open the dropdown.
- **Unadded checklist items:** text you've typed but not added is kept when you press **Save**.
- **Filtered-out cards:** if you add a card that the filter hides, a message says so.
- **Version pins:** `YamlDotNet` 18.1.2, because Aspire 17.0.2 brings in a version with a high-severity security advisory. `xunit.v3` 3.2.2, because 4.x doesn't run under the spec's `dotnet test` command.
- **Incomplete requests:** the API now refuses a request with a missing field instead of treating it as empty.

**Two serious bugs the reviews caught, now fixed**
- Sign-in attempts sent in parallel got past the five-attempt lockout.
- Loading the board while a card was moving could return another card without its checklist, and saving that card then deleted it. In a test, 31 of 150 board loads came back incomplete.

I removed the two database volumes I created, so your first run starts from the seed data.

---

I fixed findings 1–4 and added the two headers from 5. The changes are **uncommitted**, so you can read the diff first.

| Finding | Now |
|---|---|
| 1. Unlimited checklists | At most 200 items. The server enforces it, and the add-item form says so. |
| 2. Sign-in timing | Unknown email 126 ms, wrong password 139 ms, locked account 124 ms. An unknown email used to take 4 ms. |
| 3. Drop in front of a departed card | Nothing moves, and you get a message with a Reload button. |
| 4. Chosen list removed during an edit | The dropdown updates and your typed edits stay, so you can just save again. |
| 5. Security headers | `nosniff` and frame blocking on all responses. |

For finding 4, I didn't use the 409 and Reload button I suggested earlier, because reloading would have overwritten your edits.

**Verification:** all 175 tests pass, the build has no warnings and the format check is clean. The new server tests failed before the fixes. I checked the limit, the drag message and the removed-list case in headless Chrome.

**Worth knowing:**
- **Spec:** I added two lines to `SPEC.md`, for the 200-item limit and the new drag rule. It's marked as approved by the product owner, so they should hear about both.
- **Sign-in cost:** unknown and locked accounts now cost a password hash too, so flooding the sign-in page uses more CPU. Add per-IP rate limiting before any deployment.
- **Timing test:** it passed every one of seven runs, but it measures elapsed time, so it's the one that could fail now and then on a heavily loaded machine.

**Left alone:** the Content Security Policy (it needs care with Blazor and Fluent UI), the member-removal confirmation (a product decision), client unit tests, the repeated-code cleanup and the nits.

I can commit this on `main`, as the spec's workflow describes, if you like.

---

I made five commits on `main`, the branch that was checked out at the start. Nothing was pushed, and the working tree is clean.

| Commit | Change |
|---|---|
| `916cf1d` | Limit a checklist to 200 items |
| `4c161ab` | Take as long to refuse an unknown or locked account as a wrong password |
| `191bb63` | Refuse a drop in front of a card that has left the list |
| `d84e010` | Bring the card dialog's choices up to date after a refused save |
| `26a65db` | Forbid framing and content sniffing on every response |

I built, tested and format-checked each commit on its own in a fresh clone. All five pass with warnings treated as errors, ending at 175 tests (90 unit and 85 integration). `d84e010` changes only the client, which has no automated tests; I checked that fix in the browser.

Two things to carry forward:
- **Tell the product owner** about the two lines added to `SPEC.md`: the 200-item limit and the new drag rule.
- **Before any deployment**, add per-IP rate limiting on sign-in and a Content Security Policy.
