# Architecture

Task board lets small teams move cards between lists on a shared board. A web client in the browser asks a server for data and sends changes to it. Only the server reads and writes the PostgreSQL database.

![Architecture](architecture/architecture.drawio.svg)

## Parts

- **Web client** (`src/TaskBoard.Client`): shows boards, cards and dialogs, and filters cards. It only decides what to show.
- **Server** (`src/TaskBoard.Server`): serves the web client, checks each request, keeps the rules of a board and applies migrations.
- **Contracts** (`src/TaskBoard.Contracts`): the request and answer types, the text limits and the label colours.
- **Database**: PostgreSQL, in a container with a data volume.
- **AppHost** (`src/TaskBoard.AppHost`): starts the database, the server and the Aspire dashboard.
- **Aspire dashboard**: shows the logs and traces that `src/TaskBoard.ServiceDefaults` sends.

## Main flow

1. A user signs in, and the server sets a session cookie.
2. The web client asks for a board. The server makes sure that the user is a member, and answers.
3. The user drags a card, or moves it from its menu or dialog. The web client sends the move.
4. The server locks the board, checks the member again, numbers the card positions and saves.
5. The web client reads the board again and shows it.

## Rules

- Put each endpoint for one board under `/api/boards/{boardId}`. There, `BoardAccess` checks the member and locks the board for a change.
- Delete no content. A card gets an archive time, and a board or a checklist item gets a removal time.
- A move names the card that it was made on, not a position number, because the browser can have old data.
- Each request that changes data must have the `X-TaskBoard-Request` header.
- Key each list and card in the page by id and position. List and card menus stop if Blazor moves their elements.

## Security

![Security](architecture/security.drawio.svg)

- **Access**: a visitor can load the web client and sign in. A user sees their own boards, creates boards and restores the boards that they deleted. A member sees one board, changes its lists, cards and labels, and archives and restores cards. The owner also adds and removes members, and deletes the board. Other users get "not found" for the board.
- **Identity**: email and password, which the server checks with ASP.NET Core Identity. Ten wrong passwords lock the account for 5 minutes. The session cookie is `HttpOnly` and `SameSite=Strict`, and ends after 8 hours or less without use. The application uses HTTP on `localhost`. The Aspire dashboard asks for its own login token.
- **Sensitive data**: names, email addresses, password hashes and board content, in the database. Identity hashes each password. The application does not encrypt the other data. Members see the names and addresses of the other members.
- **Secrets**: Aspire makes the database password, keeps it in its secret store on the machine and gives it to the server. ASP.NET Core keeps the cookie keys in files in the home folder. The seed password is public and is only for `Development`.
- **Audit rules**: none.
- **Audit log**: none.
- **Traceability**: none. The database keeps the time of an archive or a removal, but not the person.
