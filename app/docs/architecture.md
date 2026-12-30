# Architecture

Task board lets small teams organise cards in lists on a board. The Client runs in the browser and calls the Api. The Api checks each request and keeps all data in the Database.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Client** (`src/TaskBoard.Client`): the Blazor WebAssembly screens, built with Fluent UI. It holds no data of its own.
- **Api** (`src/TaskBoard.Api`): signs users in, checks access, and is the only part that reads and writes the Database. It also serves the Client files.
- **Shared** (`src/TaskBoard.Shared`): the messages between Client and Api, the limits, and the rules for filters and due dates.
- **AppHost** (`src/TaskBoard.AppHost`): the Aspire project that starts the Database and the Api.
- **Database**: PostgreSQL in Docker, with a data volume. Migrations manage its schema.

## Main flow

1. The Client sends a change to the Api, for example a card move, with the card version that it read.
2. The Api starts a transaction, locks the board, and makes sure that the user is a member.
3. If the card has a newer version, the Api refuses the change with status 409.
4. The Api saves the change. The Client then loads the board again.

## Rules

- Every endpoint below `/api/boards/{boardId}` goes through `BoardAccess`, which locks the board for each change.
- A card save, move or remove must name the card version. A move in the same list does not increase the version.
- A removed card stays in the Database, so that a user can restore it.
- The Api applies migrations when it starts. In `Development`, it seeds a Database that has no users.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: a member can see and change a board. Only the owner can also add members, remove members and delete the board. Without sign-in, only the Client files and the sign-in and sign-out endpoints are available.
- **Identity**: a user signs in with email and password, and ASP.NET Core Identity checks them. The Api then uses an HttpOnly, SameSite=Strict cookie. Five wrong passwords lock the account for five minutes.
- **Sensitive data**: names, email addresses and board content are in the Database. Identity stores only password hashes. Each change request must carry the `X-TaskBoard` header, which stops requests from other sites.
- **Secrets**: AppHost keeps the database password in .NET user secrets and gives the Api a connection string. ASP.NET Core keeps the cookie keys in files of the server user. The demo password in the seed code is public.
- **Audit rules**: none.
- **Audit log**: none.
- **Traceability**: none.
