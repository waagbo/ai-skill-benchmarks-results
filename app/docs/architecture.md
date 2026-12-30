# Architecture

Task board lets a small team organise work as cards in lists on a board. The Client runs in the browser and calls the Server. The Server applies the rules and keeps all data in the Database.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Client** (`src/TaskBoard.Client`): the Blazor WebAssembly screens, made with Fluent UI. It holds no data after a reload.
- **Server** (`src/TaskBoard.Server`): the API, the sign-in, the access rules and the migrations. It also sends the files of the Client. Only the Server uses the Database.
- **Database**: PostgreSQL in Docker, with a data volume that stays after a restart.
- **Shared** (`src/TaskBoard.Shared`): the requests, the answers and the text limits that the Client and the Server both use.
- **AppHost** (`src/TaskBoard.AppHost`): .NET Aspire starts the Database, then the Server on `http://localhost:5080`.
- **Aspire dashboard**: shows the logs and traces that the Server sends through `src/TaskBoard.ServiceDefaults`.

## Main flow

1. A member changes something on a board, and the Client sends the change to the Server.
2. The Server locks the board in the Database, so changes to one board happen one after the other.
3. The Server makes sure that the user is a member, then applies the change in one transaction.
4. The Client loads the board again, also after a failure. A dragged card shows its new place before the answer.

## Rules

- Every change to a board goes through `ChangeBoardAsync` in the Server. It does the lock, the member check and the transaction.
- Each card has a version. The Server refuses to save, move or remove a card from an old version.
- Members see the changes of other members after a reload. There are no live updates.
- In the `Development` environment, the Server writes the sample data into an empty Database.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: a signed-in user can list their boards and create a board. A member can see and change a board. Only the owner can add or remove members and delete the board. A user who is not a member gets the same answer as for a board that does not exist.
- **Identity**: email and password, checked by the Server with ASP.NET Core Identity. Ten wrong passwords lock the user for five minutes. The session is an `HttpOnly`, `SameSite=Strict` cookie that ends after eight hours without use. There is no registration and no password reset.
- **Sensitive data**: names, email addresses, password hashes and board content, in the Database. The application uses HTTP on `localhost`.
- **Secrets**: Aspire makes the database password and keeps it in the user secrets of the AppHost. The Server gets it in its connection string. ASP.NET Core keeps the cookie keys in the profile of the user who runs the Server.
- **Audit rules**: none.
- **Audit log**: none. The application log records failed sign-ins, member changes, board deletions and card removals, but nothing keeps it.
- **Traceability**: none.
