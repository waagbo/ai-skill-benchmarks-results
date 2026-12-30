# Architecture

Task board lets small teams organise work as cards in lists on a board. A Blazor WebAssembly app in the browser calls an ASP.NET Core server, and the server keeps all data in PostgreSQL.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **AppHost** (`src/TaskBoard.AppHost`): starts PostgreSQL and the Server with .NET Aspire.
- **Browser app** (`src/TaskBoard.Client`): shows the screens. It holds no data of its own.
- **Server** (`src/TaskBoard.Server`): sends the Browser app, checks who can do what, and is the only part that uses the database.
- **Shared** (`src/TaskBoard.Shared`): the messages between the Browser app and the Server, and the rules that both use.
- **PostgreSQL**: keeps the data in the Docker volume `taskboard-postgres-data`. Migrations in `src/TaskBoard.Server/Data/Migrations` define the schema.

## Main flow

1. The user signs in, and the Server sets a session cookie.
2. The Browser app loads the whole board with one request.
3. The user makes a change, and the Browser app sends it.
4. The Server locks the board, checks the membership, saves, and commits one transaction.
5. The Browser app loads the board again, also after a failure.

## Rules

- Each change of an existing board goes through `BoardChanges`. Thus two changes of one board run one after the other.
- The Server finds each id from a request inside the board that it checked.
- A save of a card that is older than the stored card is refused.
- The Server removes no card and no board from the database. It only marks them.
- The database must answer in seconds, so that the Server replies before the Browser app gives up.
- The Server applies migrations when it starts. In `Development` it also seeds an empty database.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: only members see and change a board. Only the owner adds and removes members, and deletes the board.
- **Identity**: email address and password, checked by ASP.NET Core Identity. The session cookie is `HttpOnly` and `SameSite=Strict`.
- **Requests**: each change must have the header `X-TaskBoard`. Each response has a content security policy.
- **Sensitive data**: names, email addresses and card texts in PostgreSQL. Passwords are kept only as hashes.
- **Secrets**: Aspire generates the database password and keeps it in the user secrets of the AppHost.
- **Audit rules**: none.
- **Audit log**: none.
- **Traceability**: none. The data does not record who made a change.
