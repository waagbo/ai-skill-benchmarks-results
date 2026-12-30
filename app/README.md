# Task board

A small-team task board in the style of Trello. The specification is in [TASK.md](TASK.md).

## Run

Needs the .NET 10 SDK and Docker.

```sh
dotnet run --project src/TaskBoard.AppHost
```

The application is at <http://localhost:5080>. The first start downloads packages and the PostgreSQL image, so it takes a while.

Sign in with `alice@example.test`, `bob@example.test` or `carol@example.test`, password `Passw0rd!`. These users and the board *Website relaunch* are created in the `Development` environment when the database is empty. No other way of creating users exists yet.

The data is kept in a Docker volume named `taskboard.apphost-…-postgres-data`, and its generated password in `~/.aspire/secrets/task-board-apphost-6f1c2d9a`. To start over, stop the application and delete the volume.

## Test

```sh
dotnet test tests/TaskBoard.UnitTests          # the rules; needs nothing else
dotnet test tests/TaskBoard.IntegrationTests   # the API against PostgreSQL; needs Docker
```

There are no browser tests here; the UI is checked separately.

## Layout

| Path | Contents |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire: PostgreSQL and the web application |
| `src/TaskBoard.Web` | API, sign-in, database and migrations; also serves the client |
| `src/TaskBoard.Client` | Blazor WebAssembly UI |
| `src/TaskBoard.Contracts` | Types shared by server and client |
| `src/TaskBoard.ServiceDefaults` | Telemetry |

The rules of the application are in `src/TaskBoard.Web/Rules`, with no database or HTTP in them. The ones applied in the browser (filtering, overdue, where to go after sign-in) are in `src/TaskBoard.Client/Services`.

A schema change needs a new migration:

```sh
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Web --output-dir Data/Migrations
```

## How it behaves

- **Roles.** A board has one owner, the person who created it, and any number of members. The owner adds and removes members and can delete the board. Members can do everything else. To everyone else the board does not exist (404).
- **Users.** There is no registration, invitation email or password reset. The owner adds a member by typing the email address of someone who already has a user.
- **Cards and boards are never deleted.** *Remove card* archives the card. *Archived cards*, in the board menu, lists archived cards and restores them to the end of the list they were in. A deleted board is hidden from everyone but stays in the database; there is no screen for getting it back. Editing a card or the members does take things away: a removed checklist item, label or assignee is gone, and so are a removed member's assignments.
- **Labels.** Each board has its own. A new board starts with Content, Design, Development, Marketing and Research. Members can add and rename labels, in the five colours of the design; two labels of a board cannot share a name.
- **No overwriting.** A change that would undo what someone else has done to a card since you saw it (edited, moved or archived it) is refused, and you are told. In the card dialog, *Reload card* shows their version. Other people's changes are not pushed to open browsers; they show after a reload.
- **Moving without a mouse.** Each card has a *Move card* button (up, down, or to another list), shown on hover or keyboard focus. The card dialog also has a list selector.
- **Filtering.** Text matches titles and descriptions. Choosing several labels shows cards that have any of them. The filter is not saved.
- **Sign-in.** The session ends when the browser closes or after 12 hours without use. Ten wrong passwords lock the account for five minutes.

## Notes on the implementation

- Dragging uses Fluent UI's `FluentSortableList`. It would load SortableJS from a public CDN, so a copy is served from `wwwroot/lib/sortable` (MIT licence alongside).
- `wwwroot/js/board.js` takes the extra tab stop off the sortable list's wrappers; the *Move card* menu replaces its keyboard mode.
- The only interactive element that is not a Fluent UI component is the *Reload* link in the crash banner in `index.html`, which has to work when Blazor does not.
- Nothing is served anonymously except the application shell and its static files, which the sign-in page needs.
- This is set up for local development: plain HTTP, and data protection keys in the user profile. Hosting it for real needs HTTPS, persistent keys and a way to create users.
