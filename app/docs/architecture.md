# Architecture

Task board is a small Trello-style workspace for a team. A Blazor WebAssembly client calls an ASP.NET Core API. The API checks identity and board membership, then reads and writes PostgreSQL. .NET Aspire starts the API and the database.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Browser** (outside the system): runs the TaskBoard.Web client and shows the board to the user.
- **TaskBoard.AppHost** (`src/TaskBoard.AppHost`): starts PostgreSQL and the API. It gives the API the database connection and opens port 5080.
- **TaskBoard.Api** (`src/TaskBoard.Api`): serves the client files and the HTTP API. It checks authentication and board membership. It is the only part that writes to the database.
- **TaskBoard.Web** (`src/TaskBoard.Web`): the Blazor WebAssembly user interface. It shows the sign-in page, the board overview and the board. It sends changes to the API.
- **TaskBoard.Shared** (`src/TaskBoard.Shared`): the DTO contracts that the client and the API use.
- **Docker** (outside the system): runs the PostgreSQL container.
- **PostgreSQL** (Docker): stores users, boards, lists, cards, labels, checklist items and memberships. The schema comes from EF Core migrations.

## Main flow

1. The AppHost starts PostgreSQL and the API. The API applies migrations and seeds an empty database in Development.
2. The browser loads the Blazor app from the API on port 5080.
3. The user signs in. The API checks the password hash and sets an HttpOnly session cookie.
4. The board UI calls `/api` with the cookie. The API checks the cookie and the board membership, then reads or writes PostgreSQL.
5. The API returns board DTOs. The board page renders the lists, cards and filters.

## Rules

- Only TaskBoard.Api writes to PostgreSQL. TaskBoard.Web changes data through the API.
- Every board request checks membership in `BoardAccess`. A non-member gets 404.
- The client and the API exchange only types from TaskBoard.Shared.
- A schema change needs an EF Core migration.
- `dotnet run --project src/TaskBoard.AppHost` is the only command that starts the app.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: Anyone can use the sign-in page. A member can read and change a board. An owner can also add members. A non-member cannot see the board.
- **Identity**: A user signs in with an email address and a password. `PasswordHasher` checks the password. Cookie authentication checks the HttpOnly, SameSite Lax cookie on each API request. See [ADR 0001](adr/0001-cookie-auth-hosted-wasm.md).
- **Sensitive data**: PostgreSQL keeps password hashes and board content in a Docker volume. The cookie holds only the user id, name, email and avatar colour. The API sends the session cookie over HTTP on localhost. Put the app behind HTTPS before a deployment.
- **Secrets**: Aspire generates the PostgreSQL password. It passes the connection string to the API through configuration. The API signs cookies with data protection keys that stay in memory. A restart signs every user out.
- **Audit rules**: none. The product has no audit requirement.
- **Audit log**: none. No part records who changed a card or a list.
- **Traceability**: none beyond the signed-in user id in the request. A card records its creation time, but not its author.
