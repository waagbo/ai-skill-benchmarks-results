# Implementation Plan: Task Board V1

Source spec: SPEC.md

## Overview

Build the task board in `SPEC.md` from an empty repository: Aspire 17 AppHost with PostgreSQL, an ASP.NET Core
server that also serves a Blazor WebAssembly client on `http://localhost:5080`, and xUnit v3 unit and
integration tests. Sixteen tasks, each with its own commit on `main`. Task details and status are in
`tasks/todo.md`.

## What was checked before planning

- .NET SDK 10.0.116, Docker 29, Google Chrome, port 5080 free, no Docker volumes.
- Every package is in the local NuGet cache except `Aspire.Hosting.Testing` 17.0.2, which is on nuget.org.
- All Fluent UI components named in the spec exist in 5.1.0.
- Aspire 17 changed the AppHost shape: `Aspire.AppHost.Sdk` is obsolete. A project uses `Microsoft.NET.Sdk`,
  `Aspire.Hosting.AppHost`, `Aspire.Hosting.Dotnet` and `AddDotnetProject`. A C# AppHost also requires the
  Aspire CLI bundle, which this machine already has in `~/.aspire`.

## Architecture decisions

1. **Writes on a board are serialised** by locking the board row in the transaction. This stops two requests
   from corrupting positions, or adding a card to a list while it is being removed.
2. **Positions** are contiguous integers, renumbered on change.
3. **Card version** is bumped only on the card the user acted on, not on neighbours that shift. It is also an
   EF concurrency token. Removing a member bumps the version of cards they were assigned to.
4. **A move is sent as "before card X"** (null = end), not as an index, so it stays correct while the filter
   hides cards. Dropping below the last visible card puts the card at the end of the list.
5. **Card dialog Save** is one request with the whole card: title, description, list, due date, checklist,
   labels, assignees, version.
6. **Card labels keep the order they were added** (the reference shows "Development, Content").
7. **Access** goes through one query filter. A non-member gets 404. A member calling an owner-only action
   gets 403.
8. **CSRF:** every write must carry a custom request header. CORS is not enabled, so another origin cannot send
   it. The cookie is also HttpOnly and SameSite. No antiforgery token endpoint is needed.
9. **No `/health` or `/alive` endpoints.** They would answer signed-out callers, against `TASK.md` feature 11.
10. **Pure client rules** (filter, overdue, progress, initials) live in `TaskBoard.Contracts`, so unit tests
    need no WebAssembly project.

11. **Drag and drop uses `FluentDragContainer`** (task 2, `tasks/ui-trial.md`). On the user's direction: no
    extra JavaScript libraries, Fluent components win over the screenshot, pixel-perfection is not required.
12. **`YamlDotNet` is pinned to 18.1.2** (task 1), because Aspire 17.0.2 brings in a version with a known
    high-severity advisory.

## Changes made while building

- No initials rule was written: `FluentAvatar` derives them from the name.
- `xunit.v3` is 3.2.2: 4.x does not run under the `dotnet test` command the spec gives.
- One small script of our own, `wwwroot/js/keys.js`, for Esc and Enter (see `README.md`).
- From review, each reproduced first: sign-in locks the user's row (parallel guesses got past the lockout);
  the board is read in one snapshot (a concurrent move could return a card without its checklist);
  request bodies with missing fields are refused.

## Dependencies to be added

| Package | Why | In the spec's stack table |
| --- | --- | --- |
| `Aspire.Hosting.AppHost`, `Aspire.Hosting.PostgreSQL`, `Aspire.Hosting.Testing` 17.0.2 | Orchestration, tests | yes |
| `Aspire.Hosting.Dotnet` 17.0.2 | Aspire 17 project resources | **no** |
| `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` 17.0.2 (brings Npgsql EF Core 10) | Database client | **no** (Aspire wrapper) |
| `Microsoft.EntityFrameworkCore.Design`, `dotnet-ef` local tool 10.0.16 | Migrations | implied |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10 | Identity | yes |
| `Microsoft.AspNetCore.Components.WebAssembly`, `.Server`, `.Authorization` 10 | Client and hosting | implied |
| `Microsoft.FluentUI.AspNetCore.Components` and icons 5.1.0 | UI | yes |
| `Microsoft.Extensions.Http.Resilience`, `.ServiceDiscovery`, OpenTelemetry (template set) | ServiceDefaults | implied |
| `xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` | Tests | yes / implied |

## Task order

| # | Task | Depends on | Sign-off |
| --- | --- | --- | --- |
| 1 | Walking skeleton on port 5080 | none | DB password in user secrets |
| 2 | UI component trial | 1 | |
| 3 | Sign-in and protection | 1 | authentication |
| 4 | Board schema, seed and access rule | 3 | permissions |
| 5 | Board overview and new board | 4 | |
| 6 | Board page, read only | 2, 4 | |
| 7 | List actions | 6 | |
| 8 | Add card, card dialog core, version conflicts | 6 | |
| 9 | Checklist | 8 | |
| 10 | Labels and assignees | 8 | |
| 11 | Drag and drop | 2, 8 | |
| 12 | Filter | 6 | |
| 13 | Members | 10 | permissions |
| 14 | Archive and restore | 8 | soft delete |
| 15 | Delete board | 5, 6 | soft delete, permissions |
| 16 | Layout, accessibility and handover check | all | |

## Verification approach

- Test first for rules and API behaviour. No browser tests are committed (PO).
- UI is checked by driving the installed Chrome with throwaway scripts kept outside the repository.
- Task 2 is a trial: it produces a recorded decision, not production code, so it has no automated test.
- After tasks 4 and 13, a fresh-context security review of sign-in and access.
- Every task ends with: build with `-warnaserror`, all tests, format check, one commit.

## Risks and mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| The CLI bundle already here hides that `dotnet run` fails on a machine with only SDK and Docker | High | Task 1 runs from a copy with an empty `HOME` and NuGet cache |
| Fluent drag and drop cannot show the placeholder and tilted card | High | Trial in task 2, before the board is built; any deviation is recorded and reported |
| `data-testid` or typing does not work with Fluent web component inputs | High | Checked in the same trial |
| `Aspire.Hosting.Testing` does not fit the new AppHost shape | Medium | First integration test is part of task 1 |
| Integration tests touch the development data | High | Tests switch the data volume off; a test asserts it |
| Only Chromium is installed | Low | Final report states that Firefox and Edge were not checked |

## Open questions

None that block the build. Decisions 4, 8 and 9 and the two packages marked **no** go beyond the spec's wording.
