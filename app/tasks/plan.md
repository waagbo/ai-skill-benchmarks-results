# Implementation Plan: Task board V1

Source spec: SPEC.md

## Overview

A Trello-style board in Blazor WebAssembly and ASP.NET Core on PostgreSQL, started by an Aspire
AppHost. Nothing exists yet apart from the spec. The work goes in vertical slices: each task ends with
something that runs, has its rules written test first and gets one commit. Tasks are in `tasks/todo.md`.

## Architecture decisions

- **One origin.** The server hosts the WebAssembly client, so the cookie can stay `SameSite=Strict`.
- **Rules in `TaskBoard.Shared`.** Permissions, validation, ordering, filter, due dates and checklist
  progress are plain classes with no database or UI, so unit tests cover them.
- **One access check.** `BoardAccess` is the only way endpoints reach board data. It returns nothing
  for non-members, which the API answers as 404.
- **Card version.** Each card has a `Version` that rises only when that card changes. Save, move,
  archive and restore send the version they started from; a mismatch gives 409. Renumbering the
  neighbours after a move does not raise their version, so it causes no false conflicts.
  Removing a member raises the version of the cards they were assigned to.
- **Ordering.** Integer positions, renumbered in one transaction that first locks the board row. The
  same lock covers "remove list" against a card being added at the same time.
- **Hiding.** Removed boards, lists, cards and checklist items get a timestamp and are filtered out.
- **Packages** (all in the local NuGet cache): Fluent UI 5.1.0, Aspire 17.0.2, EF Core 10.0.x,
  Npgsql 10.0.4, Testcontainers 4.17.0, xUnit v3.

## Seed content that `TASK.md` does not give

The description and the five checklist items of *Design the pricing page* are copied from
`reference/card.png`. Other checklist items get short made-up texts matching the required counts.
Other descriptions stay empty.

## Order

1. Skeleton that starts with one command.
2. Riskiest UI questions (Fluent drag and drop, `data-testid` pass-through) before anything depends on them.
3. Sign-in, data model and seed, then the read-only board.
4. Changing things: boards, lists, cards, moving, dialog, archive, labels, filter, members.
5. Conflicts, then design and accessibility pass.

## Risks and mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Fluent drag components cannot place a card at a position | High | Task 2 tries it first. The fallback is a small HTML drag-and-drop layer, recorded in the spec |
| `data-testid` does not reach the page on some Fluent components | High | Task 2; fallback is a wrapping element or the native input |
| Aspire or port pinning prevents the one-command start on 5080 | High | Task 1 verifies it with a real run |
| Fluent UI 5.1 API differs from what I remember | Medium | Check the package's own XML docs and official docs before use |
| First start is slow (image pull, migrations) | Low | AppHost waits for the database; the server migrates before it listens |

## Verification

Per task: focused tests, `dotnet build`, full `dotnet test`, `dotnet format --verify-no-changes`, then commit.
UI tasks are also tried in Chrome against the running app. Throwaway scripts stay outside the repository.
