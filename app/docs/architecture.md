# Architecture

The application is a task board for small teams: boards with lists, and cards that people move between the lists. A Blazor WebAssembly client in the browser calls one server, and the server keeps everything in PostgreSQL. .NET Aspire starts the parts.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Client** (`src/TaskBoard.Client`): shows the boards with Fluent UI components. It keeps nothing after a reload.
- **Server** (`src/TaskBoard.Web`): serves the client files and the API, checks each request, seeds example data and applies migrations. It sends logs and traces through `src/TaskBoard.ServiceDefaults`.
- **Contracts** (`src/TaskBoard.Contracts`): the request and answer types, their limits, and the rules to reorder a list.
- **Database**: PostgreSQL in a container, with its data in a Docker volume.
- **AppHost** (`src/TaskBoard.AppHost`): starts the Database, the Server and the dashboard, and gives the Server its database password.
- **Aspire dashboard**: shows the logs, traces and settings of what the AppHost started.

## Main flow

1. A user drags a card, or picks a move in the menu of the card.
2. The Client shows the move immediately and sends it to the Server.
3. The Server locks the board, checks that the user is a member, and saves the new positions.
4. The Client loads the board again, and thus shows what the Server has.

## Rules

- Only the Server reads and writes the Database.
- Each route under `/api/boards/{boardId}` must go through `BoardAccess`, which checks the membership and locks the board for a change.
- Each query for a list, card or label on a board must also filter on that board.
- The Client only selects what to show. The Server checks each request again.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: a visitor gets the client files and the sign-in route. Each signed-in user can make a board and becomes its owner. A member sees and changes the board, and only the owner adds or removes members. Other users get "not found".
- **Identity**: ASP.NET Core Identity in the Server checks email and password, and locks an account for 5 minutes after 10 failed attempts. The session cookie is HttpOnly and SameSite=Strict, ends after 12 hours, and use extends it. A request that changes data must have the header `X-TaskBoard`. The dashboard needs the token in the link that the AppHost prints.
- **Sensitive data**: names, email addresses, password hashes and board content, all in the Database. Passwords are stored only as salted hashes. Members of a board see the names and email addresses of its members. The Server and the Database listen only on this machine.
- **Secrets**: the AppHost makes the database password, keeps it in its user secrets file, and passes it to the Database and the Server as settings. ASP.NET Core keeps the cookie keys in the user profile. The password of the example users is in the source, and the seed runs only in the `Development` environment.
- **Audit rules**: none.
- **Audit log**: none. The Server writes sign-ins, member changes and removed cards to its log output, with user ids. This output is not an audit record.
- **Traceability**: none. The Database does not record who changed a row.
