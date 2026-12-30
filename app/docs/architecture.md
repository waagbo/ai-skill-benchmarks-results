# Architecture

The system gives small teams a shared task board. A browser client calls a server, and the server stores all changes in PostgreSQL.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Local system** (`src/TaskBoard.AppHost`): groups the processes that one `dotnet run` command starts.
- **Browser client** (`src/TaskBoard.Client`): renders the Fluent UI board and calls the API.
- **AppHost** (`src/TaskBoard.AppHost`): starts the Server and PostgreSQL through Aspire.
- **Server** (`src/TaskBoard.Server`): serves the client, checks access, applies migrations, and runs the API.
- **Shared contracts** (`src/TaskBoard.Shared`): carries data contracts and card rules between the client and server.
- **PostgreSQL** (Aspire resource): keeps users, boards, lists, cards, labels, and checklist items.

## Main flow

1. The AppHost starts PostgreSQL and the Server.
2. The Server applies migrations and seeds an empty Development database.
3. The browser downloads the client from the Server.
4. The Server checks the sign-in form and issues a session cookie.
5. The Server checks the cookie and board membership for each API call.
6. The Server reads or writes PostgreSQL, and the client renders the result.

## Rules

- Only the Server reads or writes PostgreSQL.
- Every board query must include the current member.
- Only the Owner manages board members.
- Shared contracts contains no database or UI code.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: Members read and change their boards. Only each board's Owner manages its members. Anonymous users reach only the sign-in page.
- **Identity**: The Server checks an HTTP-only, SameSite=Strict session cookie. Production also requires a Secure cookie.
- **Sensitive data**: PostgreSQL holds email addresses, board content, and PBKDF2 password hashes. Each password hash has a unique salt.
- **Secrets**: Aspire supplies the database connection string. Session keys stay in server memory. A restart requires a new sign-in. Development uses the public demo password from `TASK.md`.
- **Audit rules**: None. The system keeps no history of user actions.
- **Audit log**: None.
- **Traceability**: No actor history is kept. `UpdatedAtUtc` shows only the last card change time.
