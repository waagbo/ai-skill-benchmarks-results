Source spec: SPEC.md

# Implementation Plan: Task board V1

## Overview
A Blazor WebAssembly task board with an ASP.NET Core API and PostgreSQL, started by one Aspire AppHost. Built as thin end-to-end slices; each task ends with a green build, tests, format check and one commit. Task list: `tasks/todo.md`.

## Architecture decisions
- **One board read.** `GET /api/boards/{id}` returns lists, cards, labels and members. The client reloads it after each change. Filtering is client-side.
- **One access component** (`BoardAccess`). Non-members get 404 (same as missing); a member attempting an owner action gets 403.
- **Writes are serialised per board** by locking the board row in a transaction. This keeps positions consistent and stops races between conflict checks, list removal and card adds.
- **Card conflicts** use a `Version` number on the card. It changes on save, move, archive, restore and when a removed member is unassigned. It does not change when other cards shift its position. A stale version gets 409.
- **Ordering** is an integer position, renumbered on change. A drag sends "before card X" or "end of list", so it also works while filtered.
- **Soft delete** everywhere (`ArchivedAt` / `RemovedAt`).
- **CSRF:** `SameSite=Strict` HttpOnly cookie, JSON request bodies only, no CORS.
- **UI rules** (filter, overdue, date text, initials) are pure classes in `Client/Rules`, so they are unit tested.

## Dependencies beyond the spec's Tech Stack
Approving this plan approves these (Microsoft/.NET Foundation packages plus the xUnit runner):
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design`, `dotnet-ef` (local tool), all 10.x
- `Microsoft.AspNetCore.Components.WebAssembly` and `.WebAssembly.Server`, `.Components.Authorization`
- `Aspire.Hosting.PostgreSQL`, and the OpenTelemetry, resilience and service discovery packages of the standard ServiceDefaults template
- Tests: `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`

## How each task is verified
- Server behaviour and rules: a failing test first, then code.
- Razor UI: there is no component test library (the spec excludes browser tests). UI is checked by driving the running app in headless Chrome with throwaway scripts kept outside the repository. These are not committed.
- Before each commit: `dotnet build TaskBoard.slnx -warnaserror`, `dotnet test TaskBoard.slnx`, `dotnet format TaskBoard.slnx --verify-no-changes`.

## Choices the spec leaves open
- Length limits: board, list and label names 100; card title and checklist item 200; description 10,000.
- Labels on a card keep the order they were added (as in the reference: "Development, Content").
- "More than 11 months from today" adds the year for past dates too.
- The Position field is 1-based within the chosen list.
- Seeded due dates count from the server's date on the day of seeding.

## Risks
| Risk | Impact | Mitigation |
|---|---|---|
| Fluent 5.1 drag and drop does not fit (placeholder, drop between cards, filtered drop) | High | Done early (Task 5). Fallback: native HTML drag events in Blazor, reported as a deviation |
| `data-testid` does not reach the element in some Fluent components | High | Checked in the browser from Task 2 on; fallback is a wrapper or native attribute |
| Database password changes between runs and the data volume rejects it | High | Persist it through AppHost user secrets; restart checked in Task 1 and again in Task 14 |
| "No other step" fails on a clean machine | High | Task 14 runs from a fresh clone with empty user secrets |

## Task list
See `tasks/todo.md`.
