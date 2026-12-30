var builder = DistributedApplication.CreateBuilder(args);

// The data volume keeps the password it was created with, so the password is fixed.
// It is for the local development database only.
var password = builder.AddParameter("pg-password", "TaskBoard-local-1", secret: true);

var database = builder.AddPostgres("postgres", password: password)
    .WithDataVolume("taskboard-pgdata")
    .AddDatabase("taskboard");

builder.AddDotnetProject("web", "../TaskBoard.Server/TaskBoard.Server.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();
