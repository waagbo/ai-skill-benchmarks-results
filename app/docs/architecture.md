# Architecture

Small teams use the task board to organise work as cards in lists. The browser runs the client, which calls the JSON API of the server. The server keeps all data in PostgreSQL.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **AppHost** (`src/TaskBoard.AppHost`): starts the database and the server, which answers on `http://localhost:5080`.
- **Client** (`src/TaskBoard.Client`): the Blazor WebAssembly screens. Its `Api` class sends every request.
- **Server** (`src/TaskBoard.Server`): serves the client and the API. It alone reads and writes the database.
- **Shared** (`src/TaskBoard.Shared`): the data that client and server exchange, the text limits and the rules.
- **Database**: PostgreSQL 16, with its data in a Docker volume. The server applies the migrations when it starts.

## Main flow

1. A user signs in, and the server sets a session cookie.
2. The client asks for a board. The server makes sure that the user is a member, and then sends the board.
3. The user changes something. The client sends the change with an antiforgery token.
4. The server locks the board, checks the change and saves it in one transaction.
5. The client loads the board again.

## Rules

- Every change to a board goes through `BoardAccess.Change`, which locks the board row first.
- Boards, lists and cards are marked as removed and are never deleted from the database.
- A card has two counters. A save names `Version`, and a drag names `PlaceVersion`.
- Only a drag shows its result before the server answers. If the drag fails, the card goes back.
- The client keeps the board that the server sent, and shows the drags that are not yet stored on top of it.
- The server sends the page for each address outside the API before it reads the session. Thus a reload works while the database is down.
- The server serves Sortable.js itself, so that the sortable list does not load it from a public CDN.
- The other technology decisions are in [ADR 0001](adr/0001-tech-stack.md).

## Security

![Security](architecture/security.drawio.svg)

- **Access**: a visitor can only sign in. A member sees and changes their boards. Only the owner adds or removes members and deletes the board. All other users get "Board not found".
- **Identity**: ASP.NET Core Identity checks email and password, and 5 failed attempts lock the account for 5 minutes. The session cookie is `HttpOnly` and `SameSite=Strict`. The server keeps each session in the database, so sign-out ends it. A session also ends after 14 days without use. Each change needs an antiforgery token.
- **Sensitive data**: names, email addresses, password hashes, sessions and board content are in the database. Identity hashes each password. Outside `Development`, cookies need HTTPS and HSTS is on. The seeded accounts exist only in `Development`.
- **Secrets**: Aspire makes the database password and keeps it in the user secrets of the AppHost. ASP.NET Core keeps the keys that protect cookies in files in the user profile.
- **Audit rules**: none.
- **Audit log**: none.
- **Traceability**: none.
