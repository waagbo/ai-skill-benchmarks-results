# Architecture

The task board lets small teams organise work as cards in lists. A Blazor WebAssembly client runs in the browser and calls an API. The server checks each request and stores the data in PostgreSQL.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **TaskBoard.Client** (`src/TaskBoard.Client`): shows the screens. It decides nothing about access.
- **TaskBoard.Server** (`src/TaskBoard.Server`): sign-in, access rules and the API. It also sends the client files to the browser.
- **TaskBoard.Shared** (`src/TaskBoard.Shared`): the API messages, length limits, and the rules for order, filter and due dates.
- **TaskBoard.ServiceDefaults** (`src/TaskBoard.ServiceDefaults`): telemetry and health checks.
- **TaskBoard.AppHost** (`src/TaskBoard.AppHost`): starts PostgreSQL and the server with .NET Aspire.
- **PostgreSQL**: holds users, boards, lists, cards and labels. EF Core migrations define the tables.
- **Aspire dashboard**: shows logs and traces on the developer computer.

## Main flow

1. The user signs in, and the server sends a session cookie.
2. The client asks for a board. The server makes sure that the user is a member.
3. The user moves a card. The client shows the move immediately and sends it to the server.
4. The server locks the board, stores the new positions and releases the lock.
5. The client reads the board again when no other change waits.

## Rules

- Each route below `/api/boards/{boardId}` must pass the board access check.
- Each endpoint needs a signed-in user, unless it allows anonymous access explicitly.
- Each change to members, lists, cards or labels must run while the server holds the board lock.
- A move request names the card to land before, not a position number.
- A board holds at most 50 lists, 50 labels and 1000 cards.
- Only in Development, the server migrates the database and adds demonstration data. Elsewhere, you must migrate it before you start the server.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: a visitor can only load the app files and sign in. A signed-in user sees their own boards and can create one. A member can see and change the lists, cards and labels of a board. Only the owner can add or remove members, at most 20 tries each minute, and delete the board. Each other user gets "not found".
- **Identity**: email and password, checked by ASP.NET Core Identity. The session cookie is `HttpOnly` and `SameSite=Strict`, and ends after at most 8 hours without use. Outside Development it needs HTTPS. Sign-out ends the session on the server, so a copy of the cookie stops too. Five wrong passwords lock an account for 5 minutes. One address can try to sign in 30 times each minute, 600 in Development. Each request that changes data needs the header `X-TaskBoard-Csrf`.
- **Sensitive data**: names, email addresses, board content and password hashes are in PostgreSQL. Identity hashes each password. The application does not encrypt the other data.
- **Secrets**: Aspire makes the database password and keeps it in `~/.aspire/secrets`. ASP.NET Core keeps the cookie keys in `~/.aspnet/DataProtection-Keys`, not encrypted. The password of the demonstration users is in the source, and only Development adds those users.
- **Audit rules**: none.
- **Audit log**: none. The application does not record who did what.
- **Traceability**: none. You cannot find who made a change in the data.
