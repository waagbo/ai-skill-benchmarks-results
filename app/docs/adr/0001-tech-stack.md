# Tech stack

`TASK.md` fixes the main technologies. The rest was settled at setup. The application only has to run locally for now, and no choice may be unsafe in production.

## Platform

- **C# on .NET 10.** Required by `TASK.md`. It is a long-term support release, supported until November 2028.
- **.NET Aspire 17** starts the application and its database. Required by `TASK.md`.
- **Blazor WebAssembly with Fluent UI Blazor 5.1.** Required by `TASK.md`.
- **One ASP.NET Core server** serves the Blazor app and its own JSON API from the same address. One origin allows a same-site cookie for sign-in and needs no cross-origin rules.

## Data

- **PostgreSQL 16.** `TASK.md` requires PostgreSQL. Version 16 matches the one installed on the development machine and is supported until November 2028. `Aspire.Hosting.PostgreSQL` 17.0.2 defaults to the 18.6 image, so the AppHost must set the image tag.
- **Entity Framework Core with the Npgsql provider and EF Core migrations.** `TASK.md` requires migrations. EF Core has them built in, and ASP.NET Core Identity stores its accounts through it.

## Sign-in

- **ASP.NET Core Identity**, with email and password in our own database. No external sign-in and no separate identity server.
- **Cookie session, no tokens held by browser code.** The cookie is `HttpOnly`, so script in the page cannot read it, and `SameSite=Strict`. Every request that changes data also gets an antiforgery check.
- **HTTPS outside `Development`.** There the cookie is `Secure` and HSTS is on. In `Development` the cookie follows the request, because `TASK.md` serves `http://localhost:5080`.
- **Lockout after repeated failed sign-ins**, to slow password guessing. Identity's defaults (5 attempts, 5 minutes), kept as settings.
- **Seeded accounts exist only in `Development`**, because their password is written in `TASK.md`.

## Hosting and behaviour

- **Local only**, through the AppHost. No deployment and no CI pipeline for now.
- **No live updates.** Other people's changes appear after a reload, which is acceptable for now.

## Tests

- **xUnit**: unit tests for the rules, and at least one integration test against a real PostgreSQL database.
- **No browser tests.** A separate automated check covers the browser.
