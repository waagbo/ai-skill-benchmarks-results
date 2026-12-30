# Task board

A task board for small teams. You need the .NET 10 SDK and Docker.

```sh
dotnet run --project src/TaskBoard.AppHost
```

Open http://localhost:5080 and sign in as `alice@example.test`, `bob@example.test` or `carol@example.test` with the password `Passw0rd!`. These demo users exist only in the `Development` environment. The application listens on HTTP only, so put it behind HTTPS before you share it.

- [Architecture](docs/architecture.md)
- [Testing](docs/testing.md)
