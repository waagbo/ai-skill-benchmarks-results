# Task board

A task board in the style of Trello for small teams: people organise work as cards in lists on a board and move the cards as the work progresses. The specification is `TASK.md`, with screenshots of the intended result in `reference/`.

It only has to run locally for now: no deployment and no CI pipeline. Do not make choices that would be unsafe in production. Write unit tests for the rules and at least one integration test against a real PostgreSQL database. Write no browser tests: the user has their own check. The stack is in `docs/adr/0001-technology-stack.md`.

## Agent skills

### Issue tracker

Issues are markdown files under `journal/`. See `docs/agents/issue-tracker.md`.

### Triage labels

The default names: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`, `bug`, `enhancement`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context. See `docs/agents/domain.md`.
