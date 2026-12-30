var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
// Keeps the data across restarts. Tests switch this off so that they start from an empty database.
if (builder.Configuration["TaskBoard:Persist"] != "false")
    postgres.WithDataVolume();

var database = postgres.AddDatabase("taskboarddb");

builder.AddDotnetProject("web", "../TaskBoard.Web/TaskBoard.Web.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();
