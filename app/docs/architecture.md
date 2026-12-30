# Architecture

TaskBoard lets small teams move cards between lists on shared boards. A Blazor client in the browser calls the JSON API of one ASP.NET Core server, which also sends the files of the client. The server keeps all data in PostgreSQL.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Client** (`src/TaskBoard.Client`): the screens. It decides only what to show.
- **Auth** (`src/TaskBoard.Web/Auth`): sign-in, sign-out, lockout and sessions.
- **Boards** (`src/TaskBoard.Web/Boards`): the API for boards, lists, cards, labels and members. It decides who can reach a board.
- **Shared** (`src/TaskBoard.Shared`): the API messages, and the rules that the client and the server must apply in the same way.
- **Database** (`src/TaskBoard.Web/Data`): PostgreSQL 16, its schema in EF Core migrations, and the seed data.
- **AppHost** (`src/TaskBoard.AppHost`): starts the database and the web server with .NET Aspire.

## Main flow

1. The browser loads the client, and the user signs in. Auth sets a session cookie.
2. The client asks for a board. Boards makes sure that the user is on the board.
3. The user changes something. The client sends the change with an anti-forgery token.
4. Boards locks the row of the board, makes the change in one transaction and answers.
5. The client loads the board again. Only a drag shows its result before the answer.

## Rules

- Only the server reads and writes the database.
- Every change to the content of a board goes through `ChangeBoardAsync`, so the changes to one board happen one after another.
- A card has a version and a placement. A save compares the version, and a drag compares the placement.
- A member who comes back changes the version of their cards, so an older save cannot take them off.
- A removed board, list, card or checklist item stays in the database.
- The server migrates and seeds the database only in Development. See [ADR 0001](adr/0001-tech-stack.md).

## Security

![Security](architecture/security.drawio.svg)

- **Access**: every endpoint needs a session, except sign-in and its anti-forgery token. A member can do all on a board, but only the owner adds members, removes them and deletes the board. All other users get "not found".
- **Identity**: ASP.NET Core Identity checks email and password. The cookie is HttpOnly and SameSite=Strict, and it is Secure outside Development. A session ends at sign-out, after 15 minutes without a request, or 8 hours after sign-in. Sign-in removes the sessions of the user that are over. The anti-forgery token names its user, and the client sends no change for a different user. Each refused sign-in does the work of one password check.
- **Sensitive data**: names, email addresses, board content and password hashes in the database. Outside Development, the server requires HTTPS.
- **Secrets**: Aspire makes the database password and keeps it in user secrets. ASP.NET Core keeps the keys for cookies and tokens on the server.
- **Audit rules**: none.
- **Audit log**: none.
- **Traceability**: none.
