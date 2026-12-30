# Architecture

Task board lets small teams organise work as cards in lists on a board. A client in the browser calls one server, and the server keeps all data in PostgreSQL.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **AppHost** (`src/TaskBoard.AppHost`): starts the Database and the Server with one command.
- **Server** (`src/TaskBoard.Server`): serves the Client and the JSON API, and checks each request. In Development, it migrates and seeds the Database.
- **Client** (`src/TaskBoard.Client`): shows the boards in the browser and sends changes to the Server. Two JavaScript files do what Blazor cannot do for drag and the card dialog.
- **Shared** (`src/TaskBoard.Shared`): holds the routes, the request types, and the rules that need no database or screen.
- **Database**: PostgreSQL, keeps users, sessions and boards.

## Main flow

1. A user signs in, and the Server sets a session cookie.
2. The Client asks for a board, and the Server makes sure that the user is a member.
3. The Client sends a change, and the Server stores all of it or none of it.
4. The Client loads the board again and shows the result. A drag shows its result before the answer.

## Rules

- Only the Server reads or writes the Database.
- The Server decides who can do what. The Client only hides what a user cannot do.
- Each route of one board goes through one membership check (`BoardAccess.MapBoard`).
- Changes to order, cards, labels and members of one board run one at a time (`BoardChange`).
- A card has a version. The Server refuses a save or a move that sends an old version.
- Content is never deleted permanently, only archived. See [ADR 0002](adr/0002-nothing-is-deleted-permanently.md). Sessions and links, such as a membership, are not content.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: a user sees only their boards and can create a board. A member can read and change the board, and restore archived cards. Only the Owner can add and remove members, see their email addresses, and delete the board. A deleted board is nobody's: its routes answer as for a board that does not exist.
- **Identity**: ASP.NET Core Identity checks the email address and password. After 5 failures, the account is locked for 5 minutes. Attempts for one address take turns, in one server process only. Each sign-in has a row in the Database, and its cookie works only while that row exists. Sign-out deletes the row, and a session ends after 14 days without use. A change without an anti-forgery token is refused.
- **Sensitive data**: the Database holds names, email addresses, password hashes and board content. Outside Development, the Server requires HTTPS. Behind a TLS proxy, set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, and let only the proxy reach the Server. A content security policy lets scripts come only from the application, and error answers show no internals.
- **Secrets**: Aspire keeps the database password in the user secrets of the developer. ASP.NET Core keeps the keys that protect the cookie in the user profile of the machine. The password of the seeded users is public, and these users exist only in Development.
- **Audit rules**: none.
- **Audit log**: none.
- **Traceability**: none.
