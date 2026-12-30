# Testing

Before a merge, run `dotnet test --solution TaskBoard.slnx`. All tests must pass. Docker must run on your computer.

The browser tests use Google Chrome. If your computer does not have it, Playwright downloads Chromium.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Integration | `dotnet test --project tests/TaskBoard.Data.Tests`, `dotnet test --project tests/TaskBoard.Server.Tests` | by hand | mistakes in the model, the migrations, the constraints, the seed data and the API | the network between a test and the server |
| Browser | `dotnet test --project tests/TaskBoard.Client.Tests` | by hand | mistakes in the pages and dialogs, and in how they work with the API | a slow or lost network, in some tests |

## Coverage

| Part | Integration | Browser | By hand | Not covered |
| ---- | ----------- | ------- | ------- | ----------- |
| `TaskBoard.Data`, schema | migration of a new database, model agrees with migrations, Identity key length option | | | upgrade of a database that has data |
| `TaskBoard.Data`, rules of the database | links to another board, assignee who is not a member, one owner who stays, unique email, unique label name in any case, label name and colour, deletion of rows that hold rows, label and assignee removal | | | maximum lengths, empty names other than labels, two writes at the same time |
| `TaskBoard.Data`, seed data | users and passwords, members, labels, cards, no second seed | | data after a restart | |
| `TaskBoard.Server`, startup | migration and seed data at startup, seed data in `Development` only | | startup | |
| `TaskBoard.Server`, sign-in | sign-in, sign-out, cookie settings, limit for wrong passwords, also for passwords sent at the same time, client without sign-in | | session after a restart | end of the block after wrong passwords, end of a session, equal time for the answer to an unknown address, many addresses at the same time |
| `TaskBoard.Server`, access | every API path needs sign-in, unknown API paths, non-members, removed members, owner actions, IDs of another board | | | access that stops during a request |
| `TaskBoard.Server`, boards and members | overview, board contents, new board, deletion, add and remove members, assignments of a removed member, additions at the same time | | | an addition and a removal at the same time |
| `TaskBoard.Server`, lists and labels | add, rename and move lists, add and rename labels, label names and colours | | | maximum lengths, two changes at the same time |
| `TaskBoard.Server`, cards | add, save, invalid saves, NUL characters in texts, old version, saves at the same time, move, remove, removal as a change of the card, restore | | | two moves at the same time, a move during a save, a board with many cards |
| `TaskBoard.AppHost` | | | startup with the database | |
| `TaskBoard.Client`, sign-in | | sign-in, wrong password, sign-out, pages without sign-in, return to the page after sign-in, return address of a different site | | a server that does not answer |
| `TaskBoard.Client`, boards and lists | | new board, new lists and cards, data after a reload, rename and moves of lists, two moves of a list before the server answers, rename during a move, forms for cards in two lists, a form that waits for the server, deletion, HTML in a board name, keyboard focus after the form for a new board | | errors from the server during these changes, deletion question after Back |
| `TaskBoard.Client`, board page | | seed data on the cards, overdue card, filter by text and labels, names of text boxes, light colours on a dark system | look of the board, narrow window | screen readers, Firefox, Safari |
| `TaskBoard.Client`, card moves | | drags in and between lists, drag on a filtered board and its placeholder, drag during a save, refused move, moves that fail one after another, failed move after a saved one, message of a move that fails behind a dialog, card clicked during a move, move with the keyboard | drag with touch | Firefox, Safari |
| `TaskBoard.Client`, card dialog | | all fields, unsaved changes, Escape after the focused element goes, Back while the card loads, old version, failed reload, save under way, date typed over or only in part, Escape in the name of a label, removal and restore, archive closed during a restore, cleared due date, label name in use | look of the dialog | Escape in a checklist item, a server that does not answer a save, Back during a save, a session that ends during an edit |
| `TaskBoard.Client`, members | | add and remove, unknown address, keyboard focus, one change at a time, Back closes the dialog, removed member with an open board, member who is not the owner | | a member who is already on the board |

## Manual checks

### The application keeps its data after a restart

When: you change the AppHost, the startup of the server, or the storage of the database.

1. Run `dotnet run --project src/TaskBoard.AppHost`.
2. Wait until `http://localhost:5080/health` shows `Healthy`.
3. Run the query below, and write down the ID of the board `Website relaunch`.
4. Press Ctrl+C, then do steps 1 and 2 again.
5. Run the query again. It must show the same boards, and `Website relaunch` must have the same ID.

```bash
docker exec "$(docker ps -qf name=^postgres)" sh -c 'PGPASSWORD="$POSTGRES_PASSWORD" psql -h localhost -U postgres -d taskboard -c "SELECT \"Id\", \"Name\" FROM \"Boards\""'
```

### A session stays after a restart

When: you change the sign-in or the startup of the server.

1. Run `dotnet run --project src/TaskBoard.AppHost`, and wait until `http://localhost:5080/health` shows `Healthy`.
2. Run the first command below. It must show `200`.
3. Press Ctrl+C, then do step 1 again.
4. Run the second command below. It must show `200`.

```bash
curl -c /tmp/taskboard-cookies.txt -H 'Content-Type: application/json' -d '{"email":"alice@example.test","password":"Passw0rd!"}' -o /dev/null -w '%{http_code}\n' http://localhost:5080/api/auth/login
curl -b /tmp/taskboard-cookies.txt -o /dev/null -w '%{http_code}\n' http://localhost:5080/api/auth/me
```

### The pages look like the reference design

When: you change a page, a dialog, the stylesheet or the version of Fluent UI.

1. Run `dotnet run --project src/TaskBoard.AppHost`, and wait until `http://localhost:5080/health` shows `Healthy`.
2. In a window of 1440 by 700 pixels, sign in as `alice@example.test` with the password `Passw0rd!`.
3. Open the board `Website relaunch`. It must look like `reference/board.png`. The dates are different.
4. Open the card `Design the pricing page`. It must look like `reference/card.png`.
5. Make the window 400 pixels wide. The buttons `Cancel` and `Save` must show without a scroll of the page.

### A card can be dragged with touch

When: you change the board or the drag and drop, or the version of Fluent UI.

1. Run `dotnet run --project src/TaskBoard.AppHost`, and open the board `Website relaunch` in Chrome.
2. Open the developer tools, and turn on the device toolbar.
3. Press a card for one second, drag it to a different list, and release it.
4. Reload the page. The card must be in that list.
