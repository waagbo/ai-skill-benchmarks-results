# Verification of the success criteria

Checked on 2026-12-29 in headless Google Chrome on Linux. Manual checks were driven by throwaway scripts
that are not in the repository (no browser tests, by decision of the product owner).

| # | Criterion | Automated test | Manual check |
| --- | --- | --- | --- |
| 1 | `dotnet run` serves port 5080 with only SDK and Docker | `HostingTests` | Run from a copy with empty `HOME` and NuGet cache; the Docker image was already present |
| 2 | Seed exactly as `TASK.md` | `SeedTests` | Board screenshot |
| 3 | Every test id and data attribute | — | Playwright run using only those ids: sign-in, create board, list, card, edit, move, save, remove, filter, sign-out |
| 4 | Signed out, only sign-in works | `AuthTests` | |
| 5 | Access table by direct API calls | `AccessTests`, `BoardAccessTests` | |
| 6 | Order survives reload and restart | `MoveTests`, `ListTests` (stored order) | Moved a list and a card, restarted, compared: identical |
| 7 | Keyboard only: sign in, open, move, save | — | Done with key presses only |
| 8 | Old versions change nothing and offer a reload | `CardTests`, `MoveTests`, `ArchiveTests`, `CardVersionTests` | Save, drag, remove and restore conflicts |
| 9 | Removed card listed and restorable with all fields | `ArchiveTests`, `ArchiveRulesTests` | |
| 10 | A list with cards cannot be removed | `ListTests`, `OrderingTests` | Message shown |
| 11 | Every control reachable at 1024 and 1440 px | — | Screenshots; dialog buttons checked for reachability on a nine-item card |
| 12 | Board and card dialog match the reference | — | Compared by eye; Fluent styling wins where they differ |
| 13 | Behaviour met; build, tests, format pass | all | axe-core, WCAG 2.2 AA: no violations on any screen or dialog |

## Not checked

- Firefox and Edge: only Chromium-based browsers are installed here.
- The floating drag image: the browser draws it, and headless screenshots do not show it. What was checked
  is that the card is tilted at the moment the browser captures it.
- A screen reader. Names, roles and states were read from Chrome's accessibility tree.
- Touch input, and widths under 1024 px (out of scope).
