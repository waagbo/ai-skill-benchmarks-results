# Architecture

Small teams use the task board to organise work as cards in lists. A Blazor client in the browser calls an API on one server, which keeps the data in PostgreSQL. The server also gives the client to the browser, thus both have one origin.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **TaskBoard.Client** (`src/TaskBoard.Client`): the pages and dialogs. It filters the cards and shows a move before the server has it.
- **TaskBoard.Server** (`src/TaskBoard.Server`): the API, sign-in and access rules. At startup it migrates the database, and in `Development` it adds seed data.
- **TaskBoard.Data** (`src/TaskBoard.Data`): the EF Core model, the migrations and the seed data.
- **TaskBoard.Shared** (`src/TaskBoard.Shared`): requests, responses, roles, label colours and maximum lengths.
- **TaskBoard.ServiceDefaults** (`src/TaskBoard.ServiceDefaults`): health checks and telemetry from the Aspire template.
- **TaskBoard.AppHost** (`src/TaskBoard.AppHost`): starts PostgreSQL and the server with .NET Aspire.
- **PostgreSQL**: the users and the boards, in a Docker volume.

## Main flow

1. The user signs in, and the server gives the browser a session cookie.
2. The client asks for a board. The server makes sure that the user is a member, and sends the lists and cards.
3. The user changes a card, and the client sends the change.
4. The server checks the membership and the values, and saves the change through TaskBoard.Data.
5. The client loads the board again. If someone else changed the card first, the server refuses the change, and the user can reload.

## Rules

- An endpoint about one board must be in the `board` group of `BoardEndpoints`, which lets only members in.
- The server must not delete what users make. It marks a board, card, checklist item or membership as removed.
- There are no query filters, thus each query must leave out the removed rows itself.
- `Card.Version` must go up with each change that the card dialog shows. The server refuses a save with an old number.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: anyone can load the client and try to sign in. A signed-in user sees their boards and can create one. A member sees and changes a board. Only the owner adds and removes members, and deletes the board.
- **Identity**: TaskBoard.Server checks email and password with ASP.NET Core Identity, and sets a session cookie that scripts cannot read. Other sites cannot send it. Five wrong passwords block sign-in for that address for five minutes. There is no registration and no password reset.
- **Sensitive data**: PostgreSQL holds names, email addresses, board texts and salted password hashes. The application does not encrypt them. It uses HTTP on `localhost`, not HTTPS.
- **Secrets**: the AppHost makes the database password and keeps it in `~/.aspire/secrets`. On Linux, the cookie keys are files in `~/.aspnet/DataProtection-Keys`, not encrypted. The seeded users have the password in `TASK.md`.
- **Audit rules**: none.
- **Audit log**: none.
- **Traceability**: none. The data does not record who made a change.
