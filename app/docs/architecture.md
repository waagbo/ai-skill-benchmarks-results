# Architecture

The task board is a web application for small teams. The Client runs in the browser and calls Web over HTTP. Web keeps all data in a PostgreSQL database.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Client** (`src/TaskBoard.Client`): shows the screens, as a Blazor WebAssembly app with Fluent UI Blazor. It stores nothing.
- **Web** (`src/TaskBoard.Web`): serves the Client and its API on one address. It alone checks sign-ins and access, and it alone uses the Database.
- **Shared** (`src/TaskBoard.Shared`): the data that the Client and Web send, the limits, and rules such as "overdue".
- **AppHost** (`src/TaskBoard.AppHost`): starts the Database and Web for development, with .NET Aspire.
- **Database**: PostgreSQL 18 in a Docker volume. It keeps users, sessions and boards.

## Main flow

1. A user signs in. Web checks the password, saves a session and sends a cookie.
2. The Client asks for a board. Web makes sure that the user is a member, and sends the whole board.
3. The user changes something, and the Client sends the change.
4. Web locks the board, checks the change, saves all of it or nothing, and answers.
5. The Client loads the board again.

## Rules

- Each request for one board goes through `BoardGate`, which lets in members only.
- Changes to one board run one at a time, and a repeated change does nothing. See [ADR 0002](adr/0002-changes-one-at-a-time.md).
- Web marks boards, lists, cards and checklist items as removed. It does not delete them.
- Each card has a version. Web refuses a save or a move that has an old version.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: Anyone can load the Client and try to sign in. A user can create a board. A member can read and change it. Only the owner can add or remove members, and delete or restore the board.
- **Identity**: ASP.NET Core Identity checks the email address and password, and 5 wrong passwords lock sign-in for 5 minutes. The cookie only names a session in the Database, which Web checks at each API request. A session ends at sign-out, after 15 minutes without a request, or after 4 hours.
- **Browser protection**: Web refuses a change without the header `X-TaskBoard`. A Content Security Policy permits scripts from the app only, and other sites cannot show the app in a frame.
- **Sensitive data**: Email addresses, names and boards are in the Database, and the application does not encrypt them. Passwords are PBKDF2-HMAC-SHA512 hashes with 220,000 iterations. Outside Development, browsers must use HTTPS.
- **Secrets**: Aspire makes the database password, keeps it in the user secrets of AppHost and gives it to Web. ASP.NET Core keeps the cookie keys in the profile of the operating system user. In Development, the seeded users have the public password from `TASK.md`.
- **Audit rules**: none.
- **Audit log**: none.
- **Traceability**: none.
